FROM alpine:3.24.4
RUN apk add --no-cache openssl
COPY gerar.sh /gerar.sh
# com CMD, os testes trocam o comando por "openssl ..."
CMD ["/bin/sh", "/gerar.sh"]
