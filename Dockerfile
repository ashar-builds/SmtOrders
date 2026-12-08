# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS restore
WORKDIR /src
COPY global.json Directory.Build.props dotnet-tools.json .editorconfig ./
COPY src/SmtOrders.Contracts/SmtOrders.Contracts.csproj src/SmtOrders.Contracts/
COPY src/SmtOrders.Api/SmtOrders.Api.csproj src/SmtOrders.Api/
COPY src/SmtOrders.Client/SmtOrders.Client.csproj src/SmtOrders.Client/Tailwind.targets src/SmtOrders.Client/
RUN dotnet restore src/SmtOrders.Api/SmtOrders.Api.csproj \
 && dotnet restore src/SmtOrders.Client/SmtOrders.Client.csproj -p:SkipTailwind=true

FROM restore AS publish-api
COPY src/SmtOrders.Contracts src/SmtOrders.Contracts
COPY src/SmtOrders.Api src/SmtOrders.Api
RUN dotnet publish src/SmtOrders.Api/SmtOrders.Api.csproj -c Release --no-restore -p:UseAppHost=false -o /out/api

FROM restore AS publish-web
COPY src/SmtOrders.Contracts src/SmtOrders.Contracts
COPY src/SmtOrders.Client src/SmtOrders.Client
RUN --mount=type=cache,target=/src/tools/tailwind \
    dotnet publish src/SmtOrders.Client/SmtOrders.Client.csproj -c Release --no-restore -o /out/web

FROM restore AS bundle
ARG TARGETARCH
COPY src/SmtOrders.Contracts src/SmtOrders.Contracts
COPY src/SmtOrders.Api src/SmtOrders.Api
RUN dotnet tool restore \
 && RID=$([ "$TARGETARCH" = "arm64" ] && echo linux-arm64 || echo linux-x64) \
 && dotnet ef migrations bundle --project src/SmtOrders.Api --configuration Release --self-contained -r "$RID" --force -o /out/efbundle

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS api
WORKDIR /app
COPY --from=publish-api /out/api ./
RUN mkdir -p /app/logs && chown app:app /app/logs
ENV ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_EnableDiagnostics=0
EXPOSE 8080
USER app
HEALTHCHECK --interval=15s --timeout=5s --start-period=20s --retries=5 \
  CMD bash -c 'exec 3<>/dev/tcp/127.0.0.1/8080 && printf "GET /health/ready HTTP/1.0\r\nHost: localhost\r\n\r\n" >&3 && head -n 1 <&3 | grep -q " 200 "' || exit 1
ENTRYPOINT ["dotnet", "SmtOrders.Api.dll"]

FROM nginxinc/nginx-unprivileged:alpine AS web
USER root
COPY --from=publish-web /out/web/wwwroot /usr/share/nginx/html
COPY docker/nginx.conf /etc/nginx/conf.d/default.conf
COPY docker/40-appsettings.sh /docker-entrypoint.d/40-appsettings.sh
RUN chmod 0755 /docker-entrypoint.d/40-appsettings.sh \
 && chown -R 101:0 /usr/share/nginx/html \
 && chmod -R g+rwX /usr/share/nginx/html \
 && find /usr/share/nginx/html -name '*.br' -delete
USER 101
EXPOSE 8080
HEALTHCHECK --interval=15s --timeout=5s --start-period=5s --retries=5 \
  CMD wget -q -O /dev/null http://127.0.0.1:8080/healthz || exit 1

FROM mcr.microsoft.com/dotnet/runtime-deps:11.0 AS migrate
WORKDIR /app
COPY --from=bundle /out/efbundle ./efbundle
RUN chmod 0755 /app/efbundle
USER app
ENTRYPOINT ["/bin/sh", "-c", ": \"${Database__ConnectionString:?Database__ConnectionString must be set}\"; exec /app/efbundle --connection \"$Database__ConnectionString\""]
