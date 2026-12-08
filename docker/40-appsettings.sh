#!/bin/sh
set -eu

root=/usr/share/nginx/html

case "${API_BASE_ADDRESS:-}" in
  http://*|https://*) ;;
  *)
    echo "API_BASE_ADDRESS must be set to the public http(s) address of the API, for example https://api.example.com" >&2
    exit 1
    ;;
esac

for name in AUTH0_DOMAIN AUTH0_CLIENT_ID AUTH0_AUDIENCE; do
  eval "value=\${$name:-}"
  if [ -z "$value" ]; then
    echo "$name must be set; the client cannot sign users in without it" >&2
    exit 1
  fi
done

cat > "$root/appsettings.json" <<JSON
{
  "Api": {
    "BaseAddress": "$API_BASE_ADDRESS"
  },
  "Auth0": {
    "Domain": "$AUTH0_DOMAIN",
    "ClientId": "$AUTH0_CLIENT_ID",
    "Audience": "$AUTH0_AUDIENCE"
  }
}
JSON

rm -f "$root/appsettings.json.gz" "$root/appsettings.json.br"
echo "Client configured to call $API_BASE_ADDRESS"
