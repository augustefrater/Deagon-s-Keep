import { iconPaths, type IconName } from './icon-paths';

/** Icône décorative, de la couleur et de la taille du texte. Le sens est toujours écrit à côté. */
export function Icon({ name }: { name: IconName }) {
  return (
    <svg className="dk-icon" viewBox="0 0 512 512" aria-hidden="true" focusable="false">
      <path d={iconPaths[name]} />
    </svg>
  );
}
