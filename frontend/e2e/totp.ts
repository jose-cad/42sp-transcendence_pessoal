import { createHmac } from 'node:crypto'

// O que o aplicativo autenticador faz no celular (RFC 6238). Mesmo algoritmo do Apoio/Totp.cs do core.
export function codigoTotp(chaveBase32: string): string {
  const alfabeto = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ234567'
  const bits = [...chaveBase32.toUpperCase().replaceAll(' ', '')]
    .map((c) => alfabeto.indexOf(c).toString(2).padStart(5, '0'))
    .join('')
  const chave = Buffer.from((bits.match(/.{8}/g) ?? []).map((b) => parseInt(b, 2)))
  const passo = Buffer.alloc(8)
  passo.writeBigInt64BE(BigInt(Math.floor(Date.now() / 30_000)))
  const hash = createHmac('sha1', chave).update(passo).digest()
  const numero = hash.readUInt32BE(hash[hash.length - 1] & 0xf) & 0x7fffffff
  return String(numero % 1_000_000).padStart(6, '0')
}
