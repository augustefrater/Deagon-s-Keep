import { Button, Menu, MenuItem, MenuTrigger, Popover, Separator } from 'react-aria-components';

import { paths } from '@/app/paths';

export interface AccountMenuProps {
  displayName: string;
  onLogout: () => void;
}

/**
 * Menu du compte (maquette : avatar cerclé de jaune). React Aria gère le motif « menu button » :
 * ouverture au clavier (Entrée, Espace, flèches), focus piégé dans la liste, Échap pour fermer
 * et retour du focus sur le bouton.
 */
export function AccountMenu({ displayName, onLogout }: AccountMenuProps) {
  return (
    <MenuTrigger>
      <Button className="dk-avatar-button" aria-label={`Compte de ${displayName}`}>
        <svg
          viewBox="0 0 24 24"
          aria-hidden="true"
          focusable="false"
          className="dk-avatar-button__icon"
        >
          <circle cx="12" cy="8" r="4" />
          <path d="M4 21c0-4.4 3.6-7 8-7s8 2.6 8 7z" />
        </svg>
      </Button>
      <Popover placement="bottom end" className="dk-menu-popover">
        <Menu className="dk-menu" aria-label={`Compte de ${displayName}`}>
          <MenuItem className="dk-menu__item" href={paths.profile()}>
            Profil
          </MenuItem>
          <MenuItem className="dk-menu__item" href={paths.settings()}>
            Paramètres
          </MenuItem>
          <MenuItem className="dk-menu__item" href={paths.faq()}>
            FAQ
          </MenuItem>
          <MenuItem className="dk-menu__item" href={paths.contact()}>
            Nous contacter
          </MenuItem>
          <Separator className="dk-menu__separator" />
          <MenuItem className="dk-menu__item dk-menu__item--danger" onAction={onLogout}>
            Se déconnecter
          </MenuItem>
        </Menu>
      </Popover>
    </MenuTrigger>
  );
}
