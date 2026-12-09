import {
  Button,
  Label,
  ListBox,
  ListBoxItem,
  Popover,
  Select as AriaSelect,
  SelectValue,
  type Key,
} from 'react-aria-components';

export interface SelectProps<K extends string> {
  label: string;
  options: Record<K, string>;
  value: K;
  onChange: (value: K) => void;
}

/** Liste déroulante de la charte : motif ARIA « listbox » de React Aria (clavier, frappe rapide). */
export function Select<K extends string>({ label, options, value, onChange }: SelectProps<K>) {
  return (
    <AriaSelect
      className="dk-select"
      selectedKey={value}
      onSelectionChange={(key: Key | null) => {
        if (key !== null) onChange(key as K);
      }}
    >
      <Label className="dk-field__label">{label}</Label>
      <Button className="dk-select__button">
        <SelectValue />
        <span aria-hidden="true" className="dk-select__chevron">
          ▾
        </span>
      </Button>
      <Popover className="dk-menu-popover">
        <ListBox className="dk-menu">
          {(Object.entries(options) as [K, string][]).map(([key, text]) => (
            <ListBoxItem key={key} id={key} className="dk-menu__item dk-menu__item--option">
              {text}
            </ListBoxItem>
          ))}
        </ListBox>
      </Popover>
    </AriaSelect>
  );
}
