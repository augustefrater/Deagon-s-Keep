import { Label, Meter } from 'react-aria-components';

import { Icon } from '@/shared/ui/Icon';

import type { Creature } from './dashboard-types';

/**
 * Ligne d'un personnage ou d'un PNJ (maquette : bandeau bleu avec médaillon, CA, PP, DD, PV).
 * Les abréviations sont développées pour les lecteurs d'écran (`<abbr>` et texte masqué).
 */
export function CreatureCard({ creature }: { creature: Creature }) {
  const { current, max, temporary } = creature.hitPoints;
  const hpState = current === 0 ? 'down' : current <= max / 2 ? 'hurt' : 'ok';

  return (
    <article className="dk-creature" aria-labelledby={`creature-${creature.id}`}>
      <span className="dk-creature__avatar" aria-hidden="true">
        {creature.icon ? <Icon name={creature.icon} /> : creature.name.charAt(0)}
      </span>
      <div className="dk-creature__identity">
        <h2 id={`creature-${creature.id}`} className="dk-creature__name">
          {creature.name}
        </h2>
        <p className="dk-creature__description">
          {creature.description}
          {creature.playerName && <> · joué par {creature.playerName}</>}
        </p>
        {creature.conditions.length > 0 && (
          <ul className="dk-creature__conditions" aria-label="États">
            {creature.conditions.map((condition) => (
              <li key={condition}>{condition}</li>
            ))}
          </ul>
        )}
      </div>
      <dl className="dk-creature__stats">
        <div>
          <dt>
            <abbr title="Classe d'armure">CA</abbr>
          </dt>
          <dd>{creature.armorClass}</dd>
        </div>
        <div>
          <dt>
            <abbr title="Perception passive">PP</abbr>
          </dt>
          <dd>{creature.passivePerception}</dd>
        </div>
        {creature.spellSaveDc !== undefined && (
          <div>
            <dt>
              <abbr title="Degré de difficulté des sorts">DD</abbr>
            </dt>
            <dd>{creature.spellSaveDc}</dd>
          </div>
        )}
      </dl>
      <Meter
        className={`dk-hp dk-hp--${hpState}`}
        value={current}
        maxValue={max}
        valueLabel={`${current} sur ${max}${temporary ? `, plus ${temporary} temporaires` : ''}`}
      >
        {({ percentage }) => (
          <>
            <Label className="dk-hp__label">
              <abbr title="Points de vie">PV</abbr>
            </Label>
            <span className="dk-hp__value" aria-hidden="true">
              {current}/{max}
              {temporary > 0 && <span className="dk-hp__temp"> +{temporary}</span>}
            </span>
            <span className="dk-hp__bar" aria-hidden="true">
              <span className="dk-hp__fill" style={{ width: `${percentage}%` }} />
            </span>
          </>
        )}
      </Meter>
    </article>
  );
}
