#!/bin/sh
# Gera a CA do projeto e o certificado de cada serviço, em /certs.
# Nunca sobrescreve o que já existe: na segunda subida só acerta cópias, dono e modo.
set -eu
cd /certs

# serviço:dono da chave (UID). A leitura e o curl só precisam da CA.
SERVICOS="nginx:0 postgres:999 rabbitmq:999 core:1654 cobranca:1001 evolution:0"

mkdir -p ca leitura
chmod 700 ca

if [ ! -f ca/ca.crt ]; then
  echo "gerando a CA"
  openssl genrsa -out ca/ca.key 4096
  chmod 600 ca/ca.key
  openssl req -new -key ca/ca.key -subj "/CN=transcendence CA" -out ca/ca.csr
  cat > ca/ca.ext <<EXT
basicConstraints=critical,CA:TRUE
keyUsage=critical,keyCertSign,cRLSign
subjectKeyIdentifier=hash
EXT
  openssl x509 -req -in ca/ca.csr -signkey ca/ca.key -days 3650 -sha256 \
    -extfile ca/ca.ext -out ca/ca.crt
  rm ca/ca.csr ca/ca.ext
fi

for item in $SERVICOS; do
  s=${item%%:*}
  mkdir -p "$s"
  if [ ! -f "$s/servidor.crt" ]; then
    echo "gerando o certificado de $s"
    if [ "$s" = nginx ]; then
      san="DNS:localhost,IP:127.0.0.1"
    else
      san="DNS:$s"
    fi
    cat > "$s/servidor.ext" <<EXT
basicConstraints=CA:FALSE
keyUsage=critical,digitalSignature,keyEncipherment
extendedKeyUsage=serverAuth
subjectAltName=$san
subjectKeyIdentifier=hash
authorityKeyIdentifier=keyid,issuer
EXT
    openssl genrsa -out "$s/servidor.key" 2048
    openssl req -new -key "$s/servidor.key" -subj "/CN=$s" -out "$s/servidor.csr"
    openssl x509 -req -in "$s/servidor.csr" -CA ca/ca.crt -CAkey ca/ca.key \
      -CAcreateserial -days 825 -sha256 -extfile "$s/servidor.ext" -out "$s/servidor.crt"
    rm "$s/servidor.csr" "$s/servidor.ext"
  fi
done

# sempre: cópia da CA em cada pasta, dono e modo das chaves
for item in $SERVICOS; do
  s=${item%%:*}
  dono=${item##*:}
  cp ca/ca.crt "$s/ca.crt"
  chmod 755 "$s"
  chmod 644 "$s/ca.crt" "$s/servidor.crt"
  chown "$dono:$dono" "$s/servidor.key"
  chmod 600 "$s/servidor.key"
done
cp ca/ca.crt leitura/ca.crt
chmod 755 leitura
chmod 644 leitura/ca.crt
