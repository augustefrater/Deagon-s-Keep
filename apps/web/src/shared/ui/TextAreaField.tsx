import {
  FieldError,
  Label,
  Text,
  TextArea,
  TextField as AriaTextField,
  type TextFieldProps as AriaTextFieldProps,
} from 'react-aria-components';

export interface TextAreaFieldProps extends Omit<AriaTextFieldProps, 'className' | 'children'> {
  label: string;
  description?: string;
  rows?: number;
}

/** Zone de texte sur plusieurs lignes, avec libellé, aide et erreur reliés par React Aria. */
export function TextAreaField({ label, description, rows = 6, ...props }: TextAreaFieldProps) {
  return (
    <AriaTextField {...props} className="dk-field">
      <Label className="dk-field__label">{label}</Label>
      <TextArea className="dk-field__input dk-field__input--multiline" rows={rows} />
      {description && (
        <Text slot="description" className="dk-field__description">
          {description}
        </Text>
      )}
      <FieldError className="dk-field__error" />
    </AriaTextField>
  );
}
