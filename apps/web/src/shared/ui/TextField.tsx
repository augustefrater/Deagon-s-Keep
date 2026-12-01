import {
  FieldError,
  Input,
  Label,
  Text,
  TextField as AriaTextField,
  type TextFieldProps as AriaTextFieldProps,
} from 'react-aria-components';

export interface TextFieldProps extends Omit<AriaTextFieldProps, 'className' | 'children'> {
  label: string;
  description?: string;
}

/** Champ texte : libellé, aide et message d'erreur reliés au champ par React Aria. */
export function TextField({ label, description, ...props }: TextFieldProps) {
  return (
    <AriaTextField {...props} className="dk-field">
      <Label className="dk-field__label">{label}</Label>
      <Input className="dk-field__input" />
      {description && (
        <Text slot="description" className="dk-field__description">
          {description}
        </Text>
      )}
      <FieldError className="dk-field__error" />
    </AriaTextField>
  );
}
