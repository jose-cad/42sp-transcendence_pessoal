// CNPJ numérico e alfanumérico: mesma conta e mesmos casos de teste do Cnpj.cs do core.
const PESOS_1 = [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]
const PESOS_2 = [6, ...PESOS_1]

const normalizar = (entrada: string) => entrada.replace(/[./\-\s]/g, '').toUpperCase()

// o valor de cada caractere é o código ASCII menos 48: '0' vale 0, 'A' vale 17
function digito(cnpj: string, pesos: number[]) {
  const resto = pesos.reduce((soma, peso, i) => soma + peso * (cnpj.charCodeAt(i) - 48), 0) % 11
  return String(resto < 2 ? 0 : 11 - resto)
}

export function cnpjValido(entrada: string) {
  const cnpj = normalizar(entrada)
  return (
    /^[0-9A-Z]{12}[0-9]{2}$/.test(cnpj) &&
    new Set(cnpj).size > 1 && // 00000000000000 passaria na conta
    digito(cnpj, PESOS_1) === cnpj[12] &&
    digito(cnpj, PESOS_2) === cnpj[13]
  )
}

export const formatarCnpj = (cnpj: string) => cnpj.replace(/^(.{2})(.{3})(.{3})(.{4})(.{2})$/, '$1.$2.$3/$4-$5')
