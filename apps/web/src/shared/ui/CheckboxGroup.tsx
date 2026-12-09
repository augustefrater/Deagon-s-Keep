import { CheckboxGroup as AriaCheckboxGroup, Label } from 'react-aria-components';

import { Checkbox } from './Checkbox';

export interface CheckboxGroupProps<K extends string> {
  label: string;
  options: Record<K, string>;
  value: K[];
  onChange: (value: K[]) => void;
}

/** Groupe de cases à cocher, annoncé avec son libellé (role="group"). */
export function CheckboxGroup<K extends string>({
  label,
  options,
  value,
  onChange,
}: CheckboxGroupProps<K>) {
  return (
    <AriaCheckboxGroup
      className="dk-checkbox-group"
      value={value}
      onChange={(next) => onChange(next as K[])}
    >
      <Label className="dk-field__label">{label}</Label>
      {(Object.entries(options) as [K, string][]).map(([key, text]) => (
        <Checkbox key={key} value={key}>
          {text}
        </Checkbox>
      ))}
    </AriaCheckboxGroup>
  );
}
