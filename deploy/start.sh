#!/bin/sh
set -e

export PORT=${PORT:-10000}

# Pasta dos bancos SQLite. No Render, aponte DATA_DIR para o mount path de um
# Persistent Disk (ex.: /var/data); sem disco, os dados somem a cada restart.
export DATA_DIR=${DATA_DIR:-/app/data}
mkdir -p "$DATA_DIR"

envsubst '$PORT' < /etc/gateway/nginx.conf.template > /etc/nginx/nginx.conf

exec supervisord -c /etc/gateway/supervisord.conf