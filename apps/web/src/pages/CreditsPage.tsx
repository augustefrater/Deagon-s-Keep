import { artworks, iconAuthors } from '@/features/credits/credits';
import { PageHeading } from '@/shared/a11y/PageHeading';

/** Sources et licences des visuels (mention obligatoire pour les icônes, CC BY 3.0). */
export function CreditsPage() {
  return (
    <div className="dk-stack dk-page">
      <PageHeading>Crédits</PageHeading>

      <section className="dk-panel" aria-labelledby="credits-peintures">
        <h2 id="credits-peintures">Peintures</h2>
        <p>
          Œuvres du Metropolitan Museum of Art, publiées sous licence{' '}
          <a href="https://creativecommons.org/publicdomain/zero/1.0/deed.fr">CC0 1.0</a> et
          recadrées pour l’application.
        </p>
        <ul className="dk-credits">
          {artworks.map((artwork) => (
            <li key={artwork.url}>
              <a href={artwork.url} lang="en">
                {artwork.title}
              </a>
              , {artwork.author}
              <span className="dk-credits__usage">{artwork.usage}</span>
            </li>
          ))}
        </ul>
      </section>

      <section className="dk-panel" aria-labelledby="credits-icones">
        <h2 id="credits-icones">Icônes</h2>
        <p>
          Icônes de {iconAuthors.join(' et ')}, publiées sur{' '}
          <a href="https://game-icons.net">Game-icons.net</a> sous licence{' '}
          <a href="https://creativecommons.org/licenses/by/3.0/deed.fr">CC BY 3.0</a>. Leur couleur
          a été modifiée.
        </p>
      </section>

      <section className="dk-panel" aria-labelledby="credits-cartes">
        <h2 id="credits-cartes">Cartes de jeu et police</h2>
        <p>Les quatre cartes de démonstration ont été créées pour Dragon&apos;s Keep.</p>
        <p>
          Les titres utilisent la police Cinzel, sous licence{' '}
          <a href="https://openfontlicense.org">SIL Open Font License 1.1</a>.
        </p>
      </section>
    </div>
  );
}
