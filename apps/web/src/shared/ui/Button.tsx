import {
  Button as AriaButton,
  Link as AriaLink,
  type ButtonProps as AriaButtonProps,
  type LinkProps as AriaLinkProps,
} from 'react-aria-components';

type Variant = 'primary' | 'secondary';

function classes(variant: Variant, extra?: string) {
  return ['dk-button', `dk-button--${variant}`, extra].filter(Boolean).join(' ');
}

export interface ButtonProps extends Omit<AriaButtonProps, 'className'> {
  variant?: Variant;
  className?: string;
}

/**
 * Bouton de la charte. Basé sur React Aria : clavier, pointeur, tactile et états
 * (data-pressed, data-focus-visible...) sont gérés par la bibliothèque.
 */
export function Button({ variant = 'primary', className, ...props }: ButtonProps) {
  return <AriaButton {...props} className={classes(variant, className)} />;
}

export interface LinkButtonProps extends Omit<AriaLinkProps, 'className'> {
  variant?: Variant;
  className?: string;
}

/** Lien qui a l'apparence d'un bouton (navigation, pas action). */
export function LinkButton({ variant = 'primary', className, ...props }: LinkButtonProps) {
  return <AriaLink {...props} className={classes(variant, className)} />;
}
