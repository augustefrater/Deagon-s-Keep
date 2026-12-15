import { useId } from 'react';

import {
  resetPreferences,
  setPreference,
  usePreferences,
  type Preference,
} from '@/features/preferences/preferences-store';
import { useAnnounce } from '@/shared/a11y/Announcer';
import { PageHeading } from '@/shared/a11y/PageHeading';
import { useSystemPrefersReducedMotion } from '@/shared/a11y/usePrefersReducedMotion';
import { Button } from '@/shared/ui/Button';
import { Switch } from '@/shared/ui/Switch';

interface Setting {
  key: Preference;
  label: string;
  description: string;
}

interface SettingGroup {
  title: string;
  settings: Setting[];
}

const groups: SettingGroup[] = [
  {
    title: 'Lecture',
    settings: [
      {
        key: 'boldText',
        label: 'Texte en gras',
        description: 'Affiche tout le texte en gras, pour des lettres plus épaisses.',
      },
      {
        key: 'simpleHeadings',
        label: 'Police de titres simplifiée',
        description:
          'Remplace la police décorative des titres et des boutons par celle du texte courant.',
      },
      {
        key: 'textSpacing',
        label: 'Espacement du texte augmenté',
        description:
          'Agrandit l’interligne et l’espace entre les lettres, les mots et les paragraphes.',
      },
    ],
  },
  {
    title: 'Couleurs et contraste',
    settings: [
      {
        key: 'highContrast',
        label: 'Contraste renforcé',
        description: 'Fonds noirs, texte blanc pur, contours visibles et couleurs plus vives.',
      },
      {
        key: 'underlineLinks',
        label: 'Souligner tous les liens',
        description: 'Repère les liens sans avoir à distinguer leur couleur.',
      },
    ],
  },
  {
    title: 'Mouvement et navigation',
    settings: [
      {
        key: 'reduceMotion',
        label: 'Réduire les animations',
        description: 'Coupe les transitions et les animations de l’interface.',
      },
      {
        key: 'strongFocus',
        label: 'Focus renforcé',
        description: 'Épaissit le contour de l’élément sélectionné au clavier.',
      },
    ],
  },
];

function SettingRow({ setting, value }: { setting: Setting; value: boolean }) {
  const descriptionId = useId();
  return (
    <li>
      <Switch
        label={setting.label}
        isSelected={value}
        onChange={(selected) => setPreference(setting.key, selected)}
        aria-describedby={descriptionId}
      />
      <p id={descriptionId} className="dk-settings__description">
        {setting.description}
      </p>
    </li>
  );
}

/**
 * Paramètres d'affichage. Chaque réglage s'applique tout de suite à toute l'application et
 * reste enregistré sur l'appareil. La taille du texte n'y figure pas : le zoom du navigateur
 * s'en charge.
 */
export function SettingsPage() {
  const preferences = usePreferences();
  const systemReducesMotion = useSystemPrefersReducedMotion();
  const announce = useAnnounce();

  return (
    <div className="dk-stack dk-page">
      <PageHeading>Paramètres</PageHeading>
      <p className="dk-subtitle">
        Adaptez l’affichage à vos besoins. Les réglages s’appliquent immédiatement et sont
        enregistrés sur cet appareil. Pour agrandir le texte, utilisez le zoom de votre navigateur
        (Ctrl et +).
      </p>

      {groups.map((group) => (
        <fieldset key={group.title} className="dk-panel dk-settings__group">
          <legend>{group.title}</legend>
          <ul className="dk-settings__list">
            {group.settings.map((setting) => (
              <SettingRow key={setting.key} setting={setting} value={preferences[setting.key]} />
            ))}
          </ul>
          {group.settings.some((setting) => setting.key === 'reduceMotion') &&
            systemReducesMotion && (
              <p className="dk-settings__description">
                Votre système demande déjà moins d’animations : elles restent réduites, quel que
                soit ce réglage.
              </p>
            )}
        </fieldset>
      ))}

      <div className="dk-row">
        <Button
          variant="secondary"
          onPress={() => {
            resetPreferences();
            announce('Réglages par défaut rétablis.');
          }}
        >
          Rétablir les réglages par défaut
        </Button>
      </div>
    </div>
  );
}
