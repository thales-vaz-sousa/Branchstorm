#!/bin/sh
set -e

export PORT=${PORT:-10000}

# Pasta dos bancos SQLite. No Render, aponte DATA_DIR para o mount path de um
# Persistent Disk (ex.: /var/data); sem disco, os dados somem a cada restart.
export DATA_DIR=${DATA_DIR:-/app/data}
mkdir -p "$DATA_DIR"

# Chave que assina os tokens de sessão (JWT). Configure Jwt__Secret (ou JWT_SECRET) no
# painel do Render com 32+ caracteres aleatórios. Sem ela, sorteia uma a cada subida:
# funciona, mas todo mundo precisa entrar de novo depois de um restart/spin-down.
if [ -z "${Jwt__Secret:-}" ] && [ -z "${JWT_SECRET:-}" ]; then
    echo "AVISO: Jwt__Secret não configurado; usando uma chave aleatória só desta subida." >&2
    Jwt__Secret=$(head -c 48 /dev/urandom | base64 | tr -d '\n')
    export Jwt__Secret
fi

envsubst '$PORT' < /etc/gateway/nginx.conf.template > /etc/nginx/nginx.conf

exec supervisord -c /etc/gateway/supervisord.conf