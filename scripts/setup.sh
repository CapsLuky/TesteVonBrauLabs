#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
umask 077
set -C
password=$(openssl rand -hex 16)
key=$(openssl rand -hex 48)
printf 'DEMO_USER=operator\nDEMO_PASSWORD=%s\nJWT_KEY=%s\n' "$password" "$key" > .env
echo 'Local settings saved to .env. Use DEMO_USER and DEMO_PASSWORD to sign in.'
