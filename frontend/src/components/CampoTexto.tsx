import type { ComponentProps } from 'react'
import { Controller, type Control, type FieldPath, type FieldValues } from 'react-hook-form'
import { Field, FieldError, FieldLabel } from '@/components/ui/field'
import { Input } from '@/components/ui/input'

type Props<V extends FieldValues> = Omit<ComponentProps<typeof Input>, 'name'> & {
  control: Control<V>
  name: FieldPath<V>
  rotulo: string
}

export default function CampoTexto<V extends FieldValues>({ control, name, rotulo, ...input }: Props<V>) {
  return (
    <Controller
      control={control}
      name={name}
      render={({ field, fieldState }) => (
        <Field data-invalid={fieldState.invalid} data-disabled={input.disabled}>
          <FieldLabel htmlFor={name}>{rotulo}</FieldLabel>
          <Input {...input} {...field} id={name} disabled={input.disabled} aria-invalid={fieldState.invalid} />
          <FieldError errors={[fieldState.error]} />
        </Field>
      )}
    />
  )
}
