import {
  Button,
  Input,
  Label,
  SearchField as AriaSearchField,
  type SearchFieldProps as AriaSearchFieldProps,
} from 'react-aria-components';

export interface SearchFieldProps extends Omit<AriaSearchFieldProps, 'className' | 'children'> {
  label: string;
  /** Masque visuellement le libellé quand la loupe et le contexte suffisent. */
  hideLabel?: boolean;
  /** Complète le libellé, sans jamais le remplacer. */
  placeholder?: string;
}

/** Champ de recherche (maquette : barre arrondie avec loupe). Échap efface la saisie. */
export function SearchField({ label, hideLabel = false, placeholder, ...props }: SearchFieldProps) {
  return (
    <AriaSearchField {...props} className="dk-search">
      <Label className={hideLabel ? 'dk-visually-hidden' : 'dk-field__label'}>{label}</Label>
      <div className="dk-search__box">
        <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false" className="dk-search__icon">
          <circle cx="10.5" cy="10.5" r="6.5" />
          <line x1="15.5" y1="15.5" x2="21" y2="21" />
        </svg>
        <Input className="dk-search__input" placeholder={placeholder} />
        <Button className="dk-search__clear" aria-label="Effacer la recherche">
          ×
        </Button>
      </div>
    </AriaSearchField>
  );
}
