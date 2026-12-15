import { Switch as AriaSwitch, type SwitchProps as AriaSwitchProps } from 'react-aria-components';

export interface SwitchProps extends Omit<AriaSwitchProps, 'className' | 'children'> {
  label: string;
}

/**
 * Interrupteur (rôle ARIA `switch`, état lu « activé » ou « désactivé »). L'état est aussi
 * écrit en toutes lettres, pour ne pas dépendre de la couleur ni de la position (WCAG 1.4.1) ;
 * ce texte est masqué aux lecteurs d'écran, qui annoncent déjà l'état.
 */
export function Switch({ label, ...props }: SwitchProps) {
  return (
    <AriaSwitch {...props} className="dk-switch">
      {({ isSelected }) => (
        <>
          <span className="dk-switch__track" aria-hidden="true">
            <span className="dk-switch__thumb" />
          </span>
          {label}
          <span className="dk-switch__state" aria-hidden="true">
            {isSelected ? 'Activé' : 'Désactivé'}
          </span>
        </>
      )}
    </AriaSwitch>
  );
}
