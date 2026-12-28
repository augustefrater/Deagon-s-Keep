import moonUrl from '@/assets/art/two-men-moon.webp';
import cascadeUrl from '@/assets/maps/cascade.webp';
import crypteUrl from '@/assets/maps/crypte.webp';
import { paths } from '@/app/paths';
import { PageHeading } from '@/shared/a11y/PageHeading';
import { LinkButton } from '@/shared/ui/Button';
import { Icon } from '@/shared/ui/Icon';
import type { IconName } from '@/shared/ui/icon-paths';

interface Feature {
  title: string;
  text: string;
  icon: IconName;
  imageUrl: string;
}

const features: Feature[] = [
  {
    title: 'Une table partagée en direct',
    text: 'La carte, les pions et le journal de la partie se mettent à jour chez tous les joueurs au même instant.',
    icon: 'dice',
    imageUrl: cascadeUrl,
  },
  {
    title: 'Une vue joueurs pour la télévision',
    text: 'Le maître du jeu garde ses notes et ses pions cachés ; l’écran partagé ne montre que ce que les joueurs doivent voir.',
    icon: 'screen',
    imageUrl: crypteUrl,
  },
  {
    title: 'Pensée pour tous les joueurs',
    text: 'Tout se fait au clavier et au lecteur d’écran, la carte a sa version texte, et les couleurs respectent le niveau AA.',
    icon: 'group',
    imageUrl: moonUrl,
  },
];

/**
 * Page d'accueil des visiteurs (maquette : introduction et fonctionnalités).
 * Les images et les icônes sont décoratives ; chaque bloc a un titre de niveau 2.
 */
export function HomePage() {
  return (
    <div className="dk-home">
      <div className="dk-hero">
        <div className="dk-hero__text">
          <PageHeading>Dragon&apos;s Keep</PageHeading>
          <p className="dk-hero__tagline">
            La table virtuelle de jeu de rôle pour le maître du jeu et ses joueurs, autour de la
            même table ou à distance.
          </p>
          <div className="dk-row">
            <LinkButton href={paths.register()}>Créer un compte</LinkButton>
            <LinkButton variant="secondary" href={paths.login()}>
              Se connecter
            </LinkButton>
          </div>
        </div>
      </div>

      <section aria-labelledby="fonctionnalites" className="dk-stack">
        <h2 id="fonctionnalites" className="dk-home__section-title">
          Préparez, jouez, racontez
        </h2>
        <ul className="dk-features">
          {features.map((feature) => (
            <li key={feature.title} className="dk-feature">
              <img className="dk-feature__image" src={feature.imageUrl} alt="" loading="lazy" />
              <span className="dk-feature__icon">
                <Icon name={feature.icon} />
              </span>
              <h3 className="dk-feature__title">{feature.title}</h3>
              <p className="dk-feature__text">{feature.text}</p>
            </li>
          ))}
        </ul>
      </section>
    </div>
  );
}
