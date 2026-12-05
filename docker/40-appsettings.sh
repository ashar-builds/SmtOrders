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

cat > "$root/appsettings.json" <<JSON
{
  "Api": {
    "BaseAddress": "$API_BASE_ADDRESS"
  }
}
JSON

rm -f "$root/appsettings.json.gz" "$root/appsettings.json.br"
echo "Client configured to call $API_BASE_ADDRESS"
