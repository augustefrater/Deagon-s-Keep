# Snapshot du SRD 5.2.1 — origine et licences

Ce dossier est une **copie exacte, sans aucune modification**, des fichiers JSON du SRD 5.2.1 mis en forme par le projet Open5e. L'importeur (`apps/server/src/DragonsKeep.SrdImport`) lit ces fichiers ; il n'appelle jamais l'API d'Open5e.

## Origine

| | |
|---|---|
| Projet | Open5e — <https://github.com/open5e/open5e-api> |
| Dossier copié | `data/v2/wizards-of-the-coast/srd-2024/` (33 fichiers JSON) |
| Commit | `50dbe59810ddfeed79b74ee8b434f57202f09ef5` (version 2.3.0, 4 décembre 2026) |
| Date de la copie | 22 décembre 2026 |
| Format | Fixtures Django (`model`, `pk`, `fields`), enregistrements reliés par `parent` |

Seul ce dossier a été copié. Les autres dossiers du dépôt Open5e contiennent du contenu de tiers (Kobold Press, Green Ronin, En Publishing…) sous d'autres licences : ils ne font pas partie de ce snapshot.

Vérifications faites avant la copie :

- les 2 434 enregistrements portant un champ `document` ont tous la valeur `"srd-2024"` ;
- la fiche du document (`Document.json`) indique `"licenses": ["cc-by-40"]` ;
- Open5e corrige ces données en se référant au PDF officiel du SRD 5.2.1 (`data/raw_sources/srd_5_2/README.md` de leur dépôt).

## Licence du contenu : CC BY 4.0

Le contenu de règles (textes, tables, valeurs) provient du System Reference Document 5.2.1 de Wizards of the Coast, publié sous la licence Creative Commons Attribution 4.0 International. La mention d'attribution exigée, recopiée mot pour mot depuis la page « Legal Information » du PDF officiel du SRD 5.2.1 :

> This work includes material from the System Reference Document 5.2.1 (“SRD 5.2.1”) by Wizards of the Coast LLC, available at https://www.dndbeyond.com/srd. The SRD 5.2.1 is licensed under the Creative Commons Attribution 4.0 International License, available at https://creativecommons.org/licenses/by/4.0/legalcode.

Le SRD demande de ne pas ajouter d'autre mention de Wizards of the Coast que celle-ci. Il autorise en revanche à présenter le produit comme « compatible with fifth edition » ou « 5E compatible ».

**Modifications** (exigence de la section 3(a)(1)(B) de CC BY 4.0) : les fichiers de ce dossier ne sont pas modifiés. Dragon's Keep les **transforme** à l'import : conversion dans son propre format de données, et ajout de compléments écrits à la main (`data/effects/`), qui précisent les choix, les maîtrises et les effets que la source décrit en texte, et corrigent certaines de ses erreurs.

## Licence de la mise en forme : Open5e

La structure de ces fichiers est le travail du projet Open5e, dont la licence (« Modified MIT License ») est copiée dans [`OPEN5E-LICENSE.md`](OPEN5E-LICENSE.md). Elle exclut explicitement le contenu SRD de son périmètre (« excepting … SRD content provided by 3rd-parties ») et ne revendique aucune licence sur lui : c'est la licence CC BY 4.0 ci-dessus qui s'applique au contenu.

Merci aux bénévoles d'Open5e pour ce travail de mise en forme.
