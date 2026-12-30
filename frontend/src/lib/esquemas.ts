import { z } from 'zod'
import { cnpjValido } from './cnpj'

// Mesmas regras e mensagens do core (Contas/Pedidos.cs). O core confere tudo de novo.
const aparado = (mensagem: string) => z.string().trim().min(2, mensagem).max(100, mensagem)
const nome = aparado('Informe seu nome (2 a 100 caracteres).')
const nomeLocadora = aparado('Informe o nome da locadora (2 a 100 caracteres).')
// um @ só, com algo dos dois lados e sem espaço: o que o core aceita
const email = z.string().trim().max(256, 'Informe um e-mail válido.').regex(/^[^\s@]+@[^\s@]+$/, 'Informe um e-mail válido.')
const MENSAGEM_SENHA = 'A senha precisa ter de 10 a 128 caracteres.'
const senha = z.string().min(10, MENSAGEM_SENHA).max(128, MENSAGEM_SENHA)

export const esquemaEntrar = z.object({ email, senha })
export const esquemaCadastro = z.object({ nome, nomeLocadora, email, senha })
export const esquemaCadastroConvite = z.object({ nome, email, senha })
export const esquemaCodigo = z.object({ codigo: z.string().regex(/^[0-9]{6}$/, 'O código tem 6 dígitos.') })
export const esquemaConvite = z.object({ email })
export const esquemaNome = z.object({ nome })

export const esquemaSenha = z
  .object({ senhaAtual: senha, novaSenha: senha, repetir: z.string() })
  .refine((s) => s.novaSenha === s.repetir, { path: ['repetir'], message: 'As duas senhas precisam ser iguais.' })

const MENSAGEM_SEMANAS = 'Escolha de 1 a 4 semanas, em passos de meia semana.'
export const esquemaLocadora = z.object({
  nome: nomeLocadora,
  cnpj: z.string().refine((c) => c.trim() === '' || cnpjValido(c), 'CNPJ inválido.'),
  endereco: z.string().max(300, 'O endereço pode ter até 300 caracteres.'),
  semanasCaucao: z.number().min(1, MENSAGEM_SEMANAS).max(4, MENSAGEM_SEMANAS).multipleOf(0.5, MENSAGEM_SEMANAS),
})
