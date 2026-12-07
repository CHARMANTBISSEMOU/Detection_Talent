# UltimateTalent — Trois clips pour la démonstration

Les joueurs et les rencontres viennent du championnat fictif. Les clips sont des illustrations générées pour la démonstration. Dans l’application, afficher « Démonstration — vidéo générée » et conserver les statistiques de match indépendantes des images générées.

## Préparation dans Google Flow

Générer chaque clip séparément. Choisir le format paysage 16:9 et une durée d’environ 8 secondes selon les options disponibles. Si le portrait fictif du joueur est prêt et que le mode choisi accepte une image de référence, l’utiliser pour garder la cohérence avec sa fiche. Exporter les clips en MP4 avec les noms proposés. Les maillots, les numéros et la caméra sont précisés dans chaque prompt.

## Clip 1 — Nolan Avelis déborde et centre en retrait

- **Fiche** — Nolan Avelis, ailier droit, Étoile de Mavelle FC, numéro 9.
- **Match associé** — Étoile de Mavelle FC contre Racing de Noria, 3 octobre 2026.
- **Nom du fichier** — `nolan-avelis-centre-en-retrait.mp4`.
- **Annotation attendue** — débordement puis centre en retrait. Relever le minutage après avoir regardé le clip exporté.

```text
Realistic football scouting footage, fictional adult regional-league match. Wide 16:9 shot from a fixed elevated camera on the sideline, about eight seconds in one continuous take. A right winger in a solid forest-green shirt with white number 9 receives a pass near the right touchline. He pushes the ball past a navy-shirted defender, accelerates toward the byline, and plays a low cutback toward a teammate inside the penalty area. End as the teammate receives the ball. Keep the winger, the defender, the ball and the passing lane visible. Keep both kits and the number 9 consistent throughout. Natural daylight, realistic ball movement, no logos, no overlays, no replay, no slow motion.
```

## Clip 2 — Ilyas Vernac coupe une passe en profondeur

- **Fiche** — Ilyas Vernac, défenseur central, Racing de Noria, numéro 3.
- **Match associé** — Étoile de Mavelle FC contre Racing de Noria, 3 octobre 2026.
- **Nom du fichier** — `ilyas-vernac-interception.mp4`.
- **Annotation attendue** — interception puis relance courte. Relever le minutage sur le fichier final.

```text
Realistic football scouting footage, fictional adult regional-league match. Wide 16:9 shot from a fixed elevated sideline camera, about eight seconds in one continuous take. Focus on a centre-back in a solid navy shirt with white number 3, facing a forest-green team. A green-shirted midfielder rolls a through pass toward an attacker running diagonally. The number 3 takes two steps across the passing lane, intercepts the ball on his feet and makes a short ground pass to a navy teammate. Keep the passer, runner, defender and ball in frame so the interception is easy to identify. Natural daylight, same kits throughout, realistic movement, no logos, no overlays, no zoom, no replay.
```

## Clip 3 — Milan Orsel détourne un tir au sol

- **Fiche** — Milan Orsel, gardien, Union de Belrive, numéro 1.
- **Match associé** — Racing de Noria contre Union de Belrive, 10 octobre 2026.
- **Nom du fichier** — `milan-orsel-arret-au-sol.mp4`.
- **Annotation attendue** — placement puis arrêt au sol. Relever le minutage sur le fichier final.

```text
Realistic football scouting footage, fictional adult regional-league match. Wide 16:9 shot from a fixed elevated camera beside the penalty area, about eight seconds in one continuous take. Show the full goal and the shooter. A goalkeeper in a bright yellow jersey with dark number 1 adjusts his position before a navy-shirted attacker takes a low shot toward the keeper's right. The keeper steps right, dives low and pushes the ball outside the post. End with the ball clearly beyond the goal line outside the net. Natural daylight, realistic goalkeeper technique and ball motion, no logos, no overlays, no camera cut, no replay.
```

## Où ajouter les vidéos dans UltimateTalent

**Cline gère l’interface.** Sur la fiche joueur, l’onglet **Vidéos** contient un bouton **Ajouter une vidéo**. Une fenêtre permet de sélectionner le fichier MP4 sur l’ordinateur, choisir le match associé, entrer le titre et indiquer « Vidéo générée ». Une fois la vidéo enregistrée, la fiche affiche un lecteur et les annotations horodatées. Pendant le développement de l’interface, une carte de démonstration peut représenter ce parcours en attendant l’API de dépôt.

**Antigravity gère le dépôt côté serveur et le contrat avec Cline.** Le sélecteur choisit le fichier local, puis l’application envoie le fichier à l’API. Le serveur le conserve dans son stockage, et PostgreSQL enregistre la clé du fichier, le joueur, le match, le titre et l’origine synthétique. L’interface lit la vidéo via l’API. Ainsi, les membres du groupe ouvrent le même clip depuis leurs ordinateurs, même si le fichier d’origine a été sélectionné sur un seul poste. Le serveur applique les contrôles d’accès prévus avant un usage partagé.

**Parcours de vérification.** Ouvrir la fiche de Nolan, sélectionner son MP4, choisir le match contre le Racing, enregistrer et lancer la lecture. Ouvrir ensuite la fiche depuis un autre poste connecté à la même API. Le clip doit être lisible et son étiquette de démonstration visible. Répéter avec Ilyas et Milan.
