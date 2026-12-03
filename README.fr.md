# Altium Revision Retirement

Extension C# **autonome**, chargée directement dans Altium Designer, pour passer les anciennes révisions de **composants, symboles et footprints** à l'état **Obsolete** dans le workspace actif. Elle ne dépend d'aucun bridge, serveur local ou application compagnon.

La [version 0.1.10](https://github.com/BenoitGaltier/altium-revision-retirement/releases/latest) ignore les usages en projet lors du passage à Obsolete d'une ancienne révision de composant. Elle poursuit avec les révisions admissibles et présente le motif de chaque blocage. L'archive Windows contient l'extension compilée et les deux DLL Altium nécessaires.

## Installation

Télécharger **`altium-revision-retirement-0.1.10-windows-x64.zip`** depuis la dernière release, extraire l'archive, fermer Altium puis exécuter `Install.ps1` dans le dossier extrait. [Releases GitHub](https://github.com/BenoitGaltier/altium-revision-retirement/releases/latest)

```powershell
.\Install.ps1
```

Prérequis : Windows x64, .NET Framework 4.8 et Altium Designer sous licence. `Altium.SDK.dll` et `Altium.SDK.Interfaces.dll` sont incluses dans l'archive et vérifiées par l'installateur. Altium Developer n'est pas requis. Les sources du SDK, tickets et fichiers d'activation sont exclus.

Redémarrer Altium puis ouvrir **Tools → Revision Retirement…** dans un éditeur schématique/PCB. `Install.ps1 -CheckOnly` vérifie les dépendances sans modifier l'installation. Les [instructions d'installation en anglais](docs/INSTALLATION.md) détaillent les avertissements Windows, les chemins personnalisés et les sauvegardes. Les téléchargements GitHub « Source code » sont destinés au développement ; choisir l'asset `windows-x64.zip` pour installer.

Le [guide utilisateur complet en anglais](docs/USER_GUIDE.md) couvre l'installation, les contrôles, le workflow, les erreurs et la désinstallation. Il est aussi accessible depuis le bandeau de l'extension.

L'ensemble des contrôles, états d'avancement, erreurs et confirmations de l'extension est désormais en anglais.

## Utilisation

1. Se connecter au workspace voulu dans Altium Designer.
2. La fenêtre reste ouverte sans bloquer Designer. Choisir éventuellement **Folders…**, puis saisir un **Revision ID** exact et cliquer sur **Search** pour lire toutes les anciennes révisions non Obsolete de cet élément. Sans identifiant, **Scan** parcourt les dossiers sélectionnés et leurs sous-dossiers. Le filtre s'applique aux deux modes ; une recherche sans résultat ne lance jamais de scan global. Les dernières révisions restent exclues, y compris celles masquées ou planifiées.
3. Cocher les lignes une par une, ou utiliser **Select all** pour toutes celles possédant une transition directe valide. Les révisions sans droits suffisants ou sans transition directe restent visibles avec le motif de blocage.
4. Cliquer sur **Set selected revisions to Obsolete…**. Un usage en projet n'empêche plus de traiter une révision de composant. Pour un symbole ou une empreinte, une dépendance active peut écarter la ligne.
5. Vérifier le plan et les raisons des blocages. Saisir la note de changement et confirmer. Les révisions parentes sélectionnées passent avant leurs modèles.
6. Consulter le bilan des révisions vérifiées, écartées, non vérifiées et non traitées. Les lignes restent visibles avec leur résultat. **Refresh list** relit les éléments affichés. **Stop** interrompt le lot entre deux opérations.

## Protections

La dernière révision est déterminée par l'API native et son GUID, sans tri alphabétique des numéros. Le workspace, l'utilisateur, l'historique des révisions, les droits, l'état courant et la transition sont relus avant chaque changement. L'appel natif relit à nouveau la révision après l'écriture du journal.

Une seule transition native est soumise à la fois. Aucun accès direct à la base, suppression, modification de contenu, publication ou changement de définition de lifecycle n'est implémenté. Les états de toutes les autres révisions du même item sont comparés après chaque transition, dont celui de la dernière révision.

Le journal CSV se trouve dans `%LOCALAPPDATA%\AltiumRevisionRetirement\Audit`. Il est enregistré sur disque avant chaque tentative, puis après vérification. Toute erreur ou réponse incertaine arrête le lot, sans nouvel essai automatique. Contrôler la timeline native Altium avant une reprise manuelle.

L'API utilisée ne fournit pas de transaction atomique associant le test « ancienne révision » au changement d'état. Les relectures ne constituent donc pas une garantie absolue contre une suppression/restauration de révision, modification de dépendance ou modification de lifecycle simultanée par un autre client. Coordonner ces opérations pendant le traitement. Les dépendances contrôlées sont celles exposées par l'API native et les droits de l'utilisateur. Les anciens projets conservent leurs liens mais peuvent signaler l'inapplicabilité d'une révision devenue Obsolete.

La [documentation anglaise](README.md) contient les détails de build et d'architecture. La [conception de sécurité](docs/SAFETY.md) précise les limites. Les standards de lifecycle et d'installation suivis sont ceux de la [documentation Altium](https://www.altium.com/documentation/altium-designer/connected-workspace/items/managing-revision-lifecycle) et du [DXP Developer](https://www.altium.com/documentation/altium-dxp-developer) ; cette extension indépendante n'est pas certifiée par Altium.
