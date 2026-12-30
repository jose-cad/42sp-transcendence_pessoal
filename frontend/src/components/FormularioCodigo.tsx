import { zodResolver } from '@hookform/resolvers/zod'
import { Controller, useForm } from 'react-hook-form'
import AvisoErro from '@/components/AvisoErro'
import { Button } from '@/components/ui/button'
import { Field, FieldError, FieldLabel } from '@/components/ui/field'
import { InputOTP, InputOTPGroup, InputOTPSlot } from '@/components/ui/input-otp'
import { esquemaCodigo } from '@/lib/esquemas'
import { useEnvio } from '@/lib/useEnvio'

// Código de 6 dígitos do autenticador: usado ao entrar e ao ativar o 2FA.
export default function FormularioCodigo({ caminho, aoConcluir }: { caminho: string; aoConcluir: () => unknown }) {
  const form = useForm({ resolver: zodResolver(esquemaCodigo), defaultValues: { codigo: '' } })
  const envio = useEnvio({
    form,
    aoConcluir,
    // com o campo cheio, colar outro código trocaria só o último número
    aoTerminar: () => {
      form.setValue('codigo', '')
      form.setFocus('codigo')
    },
  })
  return (
    <form noValidate className="flex flex-col gap-5" onSubmit={form.handleSubmit((corpo) => envio.enviar({ metodo: 'POST', caminho, corpo }))}>
      <Controller
        control={form.control}
        name="codigo"
        render={({ field, fieldState }) => (
          <Field data-invalid={fieldState.invalid}>
            <FieldLabel htmlFor="codigo">Código de 6 dígitos</FieldLabel>
            <InputOTP
              {...field}
              id="codigo"
              maxLength={6}
              autoComplete="one-time-code"
              aria-invalid={fieldState.invalid}
              pasteTransformer={(texto) => texto.replace(/\D/g, '')}
            >
              <InputOTPGroup>
                {[0, 1, 2, 3, 4, 5].map((i) => (
                  <InputOTPSlot key={i} index={i} className="size-10 text-base" />
                ))}
              </InputOTPGroup>
            </InputOTP>
            <FieldError errors={[fieldState.error]} />
          </Field>
        )}
      />
      <AvisoErro mensagem={envio.erro} />
      <Button type="submit" className="self-start" disabled={envio.enviando}>
        Confirmar
      </Button>
    </form>
  )
}
