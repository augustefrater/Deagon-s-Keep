import {
  Checkbox as AriaCheckbox,
  type CheckboxProps as AriaCheckboxProps,
} from 'react-aria-components';

export interface CheckboxProps extends Omit<AriaCheckboxProps, 'className' | 'children'> {
  children: string;
}

/** Case à cocher : la case et son libellé forment une seule cible cliquable de 44px. */
export function Checkbox({ children, ...props }: CheckboxProps) {
  return (
    <AriaCheckbox {...props} className="dk-checkbox">
      <span className="dk-checkbox__box" aria-hidden="true">
        <svg viewBox="0 0 16 16" focusable="false">
          <polyline points="3.5 8.5 6.5 11.5 12.5 4.5" />
        </svg>
      </span>
      {children}
    </AriaCheckbox>
  );
}
