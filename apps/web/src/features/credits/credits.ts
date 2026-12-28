/** Sources et licences des visuels. À compléter à chaque image ou icône ajoutée. */

export interface ArtworkCredit {
  title: string;
  author: string;
  /** Endroit où l'œuvre est utilisée dans l'application. */
  usage: string;
  url: string;
}

const met = (id: number) => `https://www.metmuseum.org/art/collection/search/${id}`;

/** Peintures du Metropolitan Museum of Art, programme Open Access (CC0), recadrées. */
export const artworks: ArtworkCredit[] = [
  { title: 'The Mountain Ford', author: 'Thomas Cole', usage: 'Accueil', url: met(10496) },
  {
    title: 'Island of the Dead',
    author: 'Arnold Böcklin',
    usage: 'Connexion, inscription et La Crypte du Roi-Liche',
    url: met(435683),
  },
  {
    title: 'Two Men Contemplating the Moon',
    author: 'Caspar David Friedrich',
    usage: 'Accueil et Sous la Forêt de Lune',
    url: met(438417),
  },
  {
    title: "The Rocky Mountains, Lander's Peak",
    author: 'Albert Bierstadt',
    usage: 'Les Brumes de Valcendre',
    url: met(10154),
  },
  {
    title: 'Shipwreck off Nantucket',
    author: 'William Bradford',
    usage: 'La Citadelle engloutie',
    url: met(10209),
  },
  {
    title: 'View from the Citadel Ramparts in Copenhagen by Moonlight',
    author: 'Martinus Rørbye',
    usage: 'Le Marché des Ombres',
    url: met(438952),
  },
  {
    title: 'The Mouth of a Cave',
    author: 'Hubert Robert',
    usage: "L'Écaille d'Azur",
    url: met(437470),
  },
  {
    title: 'Aqueduct in Ruins',
    author: 'Hubert Robert',
    usage: 'La Route du Sel',
    url: met(437471),
  },
  {
    title: 'Fantastic Landscape',
    author: 'Francesco Guardi',
    usage: 'La Tour du Mage fou',
    url: met(436593),
  },
];

/** Auteurs des icônes de shared/ui/icon-paths.ts : la licence CC BY 3.0 impose de les citer. */
export const iconAuthors = ['Lorc', 'Delapouite'];
