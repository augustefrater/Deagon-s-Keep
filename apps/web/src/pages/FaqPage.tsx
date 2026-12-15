import { Link } from 'react-router';

import { paths } from '@/app/paths';
import { FaqItem } from '@/features/help/FaqItem';
import { PageHeading } from '@/shared/a11y/PageHeading';

/**
 * Foire aux questions, regroupée par thème (un titre de niveau 2 par thème, un titre de
 * niveau 3 par question). Les réponses ne décrivent que ce que l'application fait déjà.
 */
export function FaqPage() {
  return (
    <div className="dk-stack dk-page">
      <PageHeading>Foire aux questions</PageHeading>
      <p className="dk-subtitle">
        Les réponses aux questions les plus courantes. Activez une question pour afficher sa
        réponse.
      </p>

      <section aria-labelledby="faq-compte" className="dk-faq">
        <h2 id="faq-compte">Compte</h2>
        <FaqItem question="Comment créer un compte ?">
          <p>
            Choisissez <Link to={paths.register()}>Inscription</Link> en haut de la page, puis
            saisissez un nom affiché, une adresse email et un mot de passe d’au moins 8 caractères.
          </p>
        </FaqItem>
        <FaqItem question="Comment changer mon nom, mon email ou mon mot de passe ?">
          <p>
            Ouvrez le menu du compte (l’icône en haut à droite), puis{' '}
            <Link to={paths.profile()}>Profil</Link>. Le changement d’email ou de mot de passe
            demande votre mot de passe actuel et déconnecte vos autres appareils.
          </p>
        </FaqItem>
        <FaqItem question="J’ai oublié mon mot de passe, que faire ?">
          <p>
            La réinitialisation par email n’est pas encore disponible.{' '}
            <Link to={paths.contact()}>Contactez-nous</Link> depuis l’adresse de votre compte et
            nous vous aiderons à le récupérer.
          </p>
        </FaqItem>
        <FaqItem question="Que veut dire « Rester connecté » ?">
          <p>
            Cochée, cette case garde votre session après la fermeture du navigateur. Ne la cochez
            pas sur un ordinateur partagé : vous serez déconnecté en fermant l’onglet.
          </p>
        </FaqItem>
        <FaqItem question="Comment supprimer mon compte ?">
          <p>
            Dans <Link to={paths.profile()}>Profil</Link>, choisissez « Supprimer mon compte » et
            confirmez avec votre mot de passe. La suppression est définitive.
          </p>
        </FaqItem>
      </section>

      <section aria-labelledby="faq-jeu" className="dk-faq">
        <h2 id="faq-jeu">Campagnes et parties</h2>
        <FaqItem question="Qu’est-ce qu’une campagne ?">
          <p>
            Une campagne regroupe une histoire, son maître du jeu, ses joueurs et ses cartes.
            Retrouvez les vôtres dans <Link to={paths.campaigns()}>Campagnes</Link>, avec une
            recherche et des filtres.
          </p>
        </FaqItem>
        <FaqItem question="Quelle différence entre la vue MJ et la vue joueurs ?">
          <p>
            La vue MJ donne au maître du jeu la carte complète, les pions cachés, le journal et les
            actions. La vue joueurs est faite pour un écran partagé, comme une télévision : elle ne
            montre que ce que les joueurs doivent voir.
          </p>
        </FaqItem>
        <FaqItem question="Les autres joueurs voient-ils mes actions en direct ?">
          <p>
            Oui. La carte, les pions et le journal de la partie se mettent à jour chez tous les
            joueurs connectés à la table. L’indicateur de connexion, en haut de la table, dit si la
            liaison est active.
          </p>
        </FaqItem>
      </section>

      <section aria-labelledby="faq-accessibilite" className="dk-faq">
        <h2 id="faq-accessibilite">Accessibilité</h2>
        <FaqItem question="Puis-je jouer uniquement au clavier ou avec un lecteur d’écran ?">
          <p>
            Oui. Tous les écrans se parcourent au clavier, et la carte a une version texte qui
            décrit la position de chaque pion. Le journal de la partie est annoncé par les lecteurs
            d’écran.
          </p>
        </FaqItem>
        <FaqItem question="Comment rendre l’affichage plus lisible ?">
          <p>
            Dans <Link to={paths.settings()}>Paramètres</Link>, vous pouvez renforcer le contraste,
            mettre le texte en gras, souligner les liens, simplifier la police des titres, espacer
            le texte, renforcer le contour de focus et réduire les animations. Pour agrandir le
            texte, utilisez le zoom de votre navigateur (Ctrl et +) : toutes les pages s’y adaptent.
          </p>
        </FaqItem>
      </section>

      <section aria-labelledby="faq-aide" className="dk-panel">
        <h2 id="faq-aide">Vous ne trouvez pas votre réponse ?</h2>
        <p>
          Écrivez-nous depuis la page <Link to={paths.contact()}>Nous contacter</Link>.
        </p>
      </section>
    </div>
  );
}
