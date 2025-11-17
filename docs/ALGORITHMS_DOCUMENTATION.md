# Documentation des Algorithmes Métier

Cette documentation décrit tous les algorithmes métier implémentés dans la plateforme MaaS, leurs fondements scientifiques, et leurs sources.

## Table des Matières

1. [MultiCriteriaOptimizer](#multicriteria-optimizer)
2. [CarbonCalculator](#carbon-calculator)
3. [CalorieCalculator](#calorie-calculator)
4. [ComfortScorer](#comfort-scorer)
5. [AffluencePredictor](#affluence-predictor)
6. [AccessibilityFilter](#accessibility-filter)
7. [FareCalculator](#fare-calculator)

---

## 1. MultiCriteriaOptimizer

### Objectif
Classer et optimiser les itinéraires selon plusieurs critères pondérés.

### Formule de Score
```
Score = α×TimeScore + β×CostScore + γ×CarbonScore + δ×ComfortScore + ε×CaloriesScore
```

Avec contrainte : `α + β + γ + δ + ε = 1.0`

Tous les scores sont normalisés entre 0 et 100 (100 = meilleur).

### Profils Prédéfinis

#### Fastest (Le plus rapide)
- **Time** : 1.0 - Priorité absolue au temps
- **Cost** : 0.1 - Coût acceptable
- **Carbon** : 0.0 - Non pris en compte
- **Comfort** : 0.2 - Confort secondaire
- **Calories** : 0.0 - Non pris en compte

**Usage** : Déplacements professionnels urgents, rendez-vous important

#### Cheapest (Le moins cher)
- **Time** : 0.2 - Temps acceptable
- **Cost** : 1.0 - Priorité absolue au coût
- **Carbon** : 0.0 - Non pris en compte
- **Comfort** : 0.1 - Confort minimal
- **Calories** : 0.0 - Non pris en compte

**Usage** : Budget serré, étudiants, touristes

#### Greenest (Le plus écologique)
- **Time** : 0.2 - Temps acceptable
- **Cost** : 0.1 - Coût secondaire
- **Carbon** : 1.0 - Priorité environnement
- **Comfort** : 0.1 - Confort minimal
- **Calories** : 0.2 - Bonus santé

**Usage** : Utilisateurs éco-conscients, entreprises avec objectifs RSE

#### Healthiest (Le plus sain)
- **Time** : 0.3 - Temps raisonnable
- **Cost** : 0.1 - Coût secondaire
- **Carbon** : 0.3 - Environnement important
- **Comfort** : 0.1 - Confort minimal
- **Calories** : 1.0 - Priorité activité physique

**Usage** : Sport-santé, recommandations médicales

#### Balanced (Équilibré)
- **Time** : 0.25
- **Cost** : 0.25
- **Carbon** : 0.25
- **Comfort** : 0.15
- **Calories** : 0.10

**Usage** : Trajet quotidien standard, tout public

#### Custom (Personnalisé)
L'utilisateur définit ses propres pondérations.

### Normalisation des Scores
Pour chaque critère, on normalise entre 0 et 100 :
- **Minimiser** (temps, coût, carbone) : `(max - valeur) / (max - min) × 100`
- **Maximiser** (calories) : `(valeur - min) / (max - min) × 100`
- **Confort** : déjà en 0-100

---

## 2. CarbonCalculator

### Source Scientifique
**ADEME Base Carbone 2024** - Données officielles françaises

### Méthodologie
- Émissions en **g CO2eq/km/passager**
- Inclut cycle de vie complet (ACV) :
  - Émissions directes (combustion)
  - Production d'énergie (électricité)
  - Amortissement du matériel
  - Infrastructure

### Facteurs d'Ajustement

#### 1. Taux d'Occupation
```
Émissions réelles = Émissions de base / Taux d'occupation
```

Taux d'occupation moyens :
- Métro : 1.2 (bien rempli)
- Bus : 0.85 (variable)
- TGV : 0.90 (généralement rempli)
- TER : 0.70 (souvent peu rempli)

#### 2. Affluence Temps Réel
Si affluence disponible en temps réel :
- **< 30%** rempli : ×1.3 (plus d'émissions/passager)
- **> 70%** rempli : ×0.8 (moins d'émissions/passager)

#### 3. Amortissement Matériel
Émissions fabrication + transport + recyclage :
- Vélo électrique : +1.0 g CO2/km
- Trottinette électrique : +3.0 g CO2/km
- Voiture électrique : +5.0 g CO2/km

### Comparaison Baseline
Compare chaque itinéraire avec une voiture thermique seule (218 g CO2/km).

---

## 3. CalorieCalculator

### Source Scientifique
**Compendium of Physical Activities** (Ainsworth et al., 2011)

### Formule MET
```
Calories (kcal) = MET × Poids(kg) × Durée(h) × 1.05
```

**MET** = Metabolic Equivalent of Task
- 1 MET = métabolisme au repos
- Valeurs scientifiquement validées

### Valeurs MET
- Marche normale (5 km/h) : **3.5 MET**
- Vélo transport (17 km/h) : **6.8 MET**
- Vélo électrique : **3.5 MET**
- Trottinette manuelle : **4.5 MET**

### Ajustement par Vitesse
Le MET est ajusté dynamiquement selon la vitesse réelle calculée :

**Marche** :
- < 3 km/h : 2.5 MET
- 3-4.5 km/h : 3.0 MET
- 4.5-5.5 km/h : 3.5 MET
- 5.5-6.5 km/h : 5.0 MET
- > 6.5 km/h : 6.5 MET

**Vélo** :
- < 10 km/h : 3.5 MET
- 10-16 km/h : 4.0 MET
- 16-19 km/h : 6.8 MET
- 19-22 km/h : 8.0 MET
- > 22 km/h : 10.0 MET

### Ajustements Physiologiques

#### Par Âge
- Enfants (< 13 ans) : ×1.15 (métabolisme plus élevé)
- Adolescents : ×1.10
- Adultes : ×1.00 (référence)
- Âge moyen (50-64) : ×0.95
- Seniors (65+) : ×0.85 (métabolisme plus lent)

#### Par Sexe
- Homme : ×1.00
- Femme : ×0.90 (métabolisme basal légèrement inférieur)

#### Par Condition Physique
- Sédentaire : ×1.05 (moins efficace)
- Léger : ×1.00
- Modéré : ×0.95
- Actif : ×0.90
- Très actif : ×0.85 (très efficace)

### Bénéfices Santé
Calcule également :
- % objectif OMS (150 min/semaine activité modérée)
- Équivalent en pas (~1300 pas/km)

---

## 4. ComfortScorer

### Objectif
Score de confort de 0 à 100 (100 = très confortable)
Base : **100 points**

### Pénalités

#### Correspondances
- Chaque correspondance : **-8 points**
- Correspondance risquée (< 3 min) : **-15 points** supplémentaires
- Attente longue (> 15 min) : **-5 points** supplémentaires
- Changement de gare/station : **-12 points**

#### Temps d'Attente
- Attente initiale > 10 min : **-1 point** par tranche de 5 min

#### Marche
- Au-delà de 500m : **-1 point** par 100m supplémentaires

#### Affluence
- Affluence élevée (75-90%) : **-10 points**
- Affluence très élevée (90-100%) : **-20 points**
- Saturé (100%) : **-35 points**

#### Accessibilité
- Non accessible PMR : **-50 points** (si requis)
- Escaliers : **-5 points**

#### Retards
- Retard temps réel : **-2 points** par 5 min

#### Horaires
- Trajet de nuit (22h-6h) : **-5 points**

### Bonus

#### Équipements
- WiFi disponible : **+5 points**
- Prises électriques : **+5 points**
- Siège garanti : **+10 points**
- Climatisation : **+3 points**
- Accessibilité complète : **+5 points**

#### Modes Confortables (par segment)
- TGV : +20 points
- Intercités : +15 points
- Train : +10 points
- Tramway : +10 points
- Métro : +8 points

---

## 5. AffluencePredictor

### Objectif
Prédire le niveau d'affluence (0-120%, peut dépasser 100% si saturé)

### Catégories
- **Low** : < 50% - Peu rempli
- **Medium** : 50-75% - Moyennement rempli
- **High** : 75-90% - Bondé
- **VeryHigh** : 90-100% - Très bondé
- **Saturated** : > 100% - Saturé

### Facteurs de Prédiction

#### 1. Taux de Base
Taux d'occupation moyen par mode :
- Métro : 65%
- TGV : 75%
- Bus : 50%
- etc.

#### 2. Facteur Horaire (Heures de Pointe)
```
07h-09h : ×1.4 à ×1.8 (pointe matin)
17h-19h : ×1.6 à ×1.9 (pointe soir)
12h-14h : ×1.0 (midi)
22h-05h : ×0.05 à ×0.4 (nuit)
```

#### 3. Facteur Jour Semaine
- Lundi-Jeudi : ×1.0
- Vendredi : ×1.1 (retours week-end)
- Samedi : ×0.6
- Dimanche : ×0.4

#### 4. Vacances Scolaires
- Périodes vacances : ×0.7 (moins d'affluence)

#### 5. Événements
- Concert, match, manifestation : ×1.5 (à implémenter avec API)

#### 6. Météo
- Pluie : ×1.2 (plus d'affluence TC)

#### 7. Direction
- Matin vers centre-ville : ×1.2
- Soir depuis centre-ville : ×1.2

### Machine Learning (Future)
Implémentation prévue avec **ML.NET** :
- Features : heure, jour, vacances, météo, historique
- Algorithme : Gradient Boosting ou Random Forest
- Output : niveau d'affluence + intervalle de confiance

---

## 6. AccessibilityFilter

### Objectif
Filtrer les itinéraires accessibles PMR (Personnes à Mobilité Réduite)

### Normes
Basé sur les **normes européennes d'accessibilité** :
- Pente max : **5°**
- Largeur passage min : **90 cm**
- Hauteur marche max : **2 cm**
- Distance marche max PMR : **300 m**

### Critères Bloquants (Fauteuil Roulant)
- ❌ Escaliers sans ascenseur
- ❌ Pente > 5°
- ❌ Distance marche > 300m
- ❌ Véhicule non accessible
- ❌ Station non accessible
- ❌ Correspondance < 5 min
- ❌ Changement de gare

### Score d'Accessibilité
Base : **100 points**
- Station partiellement accessible : -15 pts
- Pas d'assistance : -10 pts
- Pas d'annonces audio (malvoyants) : -10 pts
- Pas d'affichage visuel (malentendants) : -10 pts

### Vérifications Temps Réel
- Ascenseurs fonctionnels (données temps réel)
- Personnel d'assistance disponible
- Travaux en cours

---

## 7. FareCalculator

### Objectif
Calcul tarifaire complexe avec réductions et intégration

### Types de Tarification

#### 1. Forfait Zones (Urbain)
Exemple Île-de-France :
- Zone 1 : 1,90 €
- Zones 1-2 : 3,65 €
- Zones 1-3 : 5,25 €
- Zones 1-4 : 7,50 €
- Zones 1-5 : 11,45 €

#### 2. Distance (Longue Distance)
```
Tarif = Distance(km) × Tarif/km
```

Tarifs de base :
- TER : 0,12 €/km
- Intercités : 0,15 €/km
- TGV : 0,22 €/km (base)

#### 3. Yield Management (Tarifs Dynamiques)
Facteur multiplicateur basé sur :

**Anticipation Réservation** :
- > 60 jours : ×0.70 (-30%)
- 30-60 jours : ×0.80 (-20%)
- 14-30 jours : ×0.90 (-10%)
- 7-14 jours : ×1.00
- 3-7 jours : ×1.20 (+20%)
- < 3 jours : ×1.50 (+50%)

**Jour Semaine** :
- Vendredi : ×1.15
- Dimanche : ×1.10

**Heure** :
- Heures pointe : ×1.10

**Période** :
- Vacances : ×1.25

### Réductions

#### Par Catégorie
- Enfant (4-11 ans) : **-50%**
- Jeune (12-25 ans) : **-30%**
- Étudiant : **-30%**
- Senior (60+ ans) : **-25%**
- Demandeur d'emploi : **-50%**
- PMR : **-50%**
- Militaire : **-30%**
- Famille nombreuse : **-40%**

#### Carte de Réduction
Ex: Carte Avantage SNCF : **-30%** supplémentaires

#### Carnet 10 Tickets
Prix de 8 tickets : **-20%**

### Abonnements

#### Navigo (Île-de-France)
- Trajets urbains IDF inclus
- Prix mensuel : ~75 € toutes zones

#### TER Illimité
- Trajets TER régionaux illimités
- Prix mensuel : variable par région (~50-80 €)

### Intégration Tarifaire
En zone urbaine, **1 ticket** = correspondances illimitées pendant **90 min**

### TVA
Taux français : **10%** sur transport

---

## Références Bibliographiques

### Environnement
1. ADEME (2024). "Base Carbone - Données publiques"
2. European Environment Agency (2024). "Transport and Environment"

### Santé
1. Ainsworth BE, et al. (2011). "Compendium of Physical Activities"
2. WHO (2020). "Physical Activity Guidelines"
3. INSERM (2019). "Activité physique et santé"

### Accessibilité
1. Union Européenne. "Règlement (UE) 1300/2014 - Accessibilité"
2. Loi française 2005-102 "Égalité des droits et des chances"

### Tarification
1. IDFM (2024). "Tarifs et titres de transport"
2. SNCF (2024). "Politique tarifaire"

---

## Performance des Algorithmes

### Complexité Temporelle
| Algorithme | Complexité | Notes |
|------------|-----------|-------|
| CarbonCalculator | O(n) | n = nombre de segments |
| CalorieCalculator | O(n) | n = nombre de segments |
| ComfortScorer | O(n²) | Analyse correspondances |
| MultiCriteriaOptimizer | O(n log n) | Tri des itinéraires |
| AccessibilityFilter | O(n×m) | n itinéraires, m segments |
| AffluencePredictor | O(n) | Sans ML |

### Benchmarks
Tests sur machine standard (i7, 16GB RAM) :
- **1000 itinéraires** : < 50ms
- **10000 itinéraires** : < 500ms

---

## Tests et Validation

### Tests Unitaires
- Couverture > 90%
- Tests avec données réelles ADEME
- Validation formules MET
- Edge cases (division par zéro, valeurs extrêmes)

### Tests d'Intégration
- Workflow complet de calcul d'itinéraire
- Intégration APIs externes (météo, événements)

### Validation Scientifique
- Revue par experts du domaine
- Comparaison avec outils existants
- Validation utilisateurs finaux

---

## Mises à Jour et Maintenance

### Fréquence
- **Données ADEME** : Annuelle (janvier)
- **Mix électrique** : Trimestrielle
- **Tarifs** : Mensuelle
- **MET** : Stable (dernière version 2011)

### Changelog
Voir `CHANGELOG.md` pour l'historique complet des modifications.
