#!/bin/sh
set -eu
chown -R app:app /data
cd /app
exec su -s /bin/sh app -c "dotnet TaskManager.Api.dll"
