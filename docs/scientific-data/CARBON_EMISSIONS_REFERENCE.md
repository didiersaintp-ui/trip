# Référence des Émissions de CO2

## Source
**ADEME Base Carbone 2024**
https://base-emcarbone.ademe.fr/

## Méthodologie
- Émissions exprimées en **g CO2eq/km/passager**
- Inclut l'amortissement du matériel et des infrastructures
- Mix électrique français : **60g CO2/kWh** (nucléaire 70% + renouvelables 25%)
- Taux d'occupation moyens pris en compte

## Données par Mode de Transport

### Modes Actifs (0 émission directe)
| Mode | Émission (g CO2/km) | Notes |
|------|---------------------|-------|
| Marche | 0 | Aucune émission |
| Vélo mécanique | 0 | Aucune émission |
| Vélo électrique | 2.5 | Production électricité + amortissement batterie (500 cycles) |
| Trottinette manuelle | 0 | Aucune émission |

### Modes Partagés Électriques
| Mode | Émission (g CO2/km) | Notes |
|------|---------------------|-------|
| Trottinette électrique | 20 | Fabrication + repositionnement + électricité |
| Vélo en libre-service | 0 | Mécanique |

### Transport en Commun - Bus
| Mode | Émission (g CO2/km) | Taux occupation | Notes |
|------|---------------------|-----------------|-------|
| Bus thermique | 68 | 15 passagers | Diesel, norme Euro 6 |
| Bus hybride | 45 | 15 passagers | Diesel + électrique |
| Bus électrique | 20 | 15 passagers | Batterie, mix FR |

### Transport en Commun - Rail Électrique
| Mode | Émission (g CO2/km) | Taux occupation | Notes |
|------|---------------------|-----------------|-------|
| Tramway | 4 | 150 passagers | Mix électrique FR |
| Métro | 4 | 200 passagers | Mix électrique FR |
| RER / S-Bahn | 6 | 180 passagers | Mix électrique FR + diesel ponctuel |

### Trains
| Mode | Émission (g CO2/km) | Taux occupation | Notes |
|------|---------------------|-----------------|-------|
| TER (train régional) | 29.4 | 120 passagers | Électrique + diesel |
| Intercités | 26 | 150 passagers | Électrique principalement |
| TGV / ICE | 3.2 | 450 passagers | 100% électrique, très rempli |

### Transport Maritime
| Mode | Émission (g CO2/km) | Notes |
|------|---------------------|-------|
| Ferry | 115 | Mazout lourd, variable selon taille |

### Voitures Individuelles
| Mode | Émission (g CO2/km) | Occupation | Notes |
|------|---------------------|-----------|-------|
| Voiture thermique seul | 218 | 1 passager | Essence/Diesel, véhicule moyen |
| Voiture électrique | 20 | 1 passager | Mix FR + amortissement batterie |
| Covoiturage 2 pers. | 109 | 2 passagers | 218/2 |
| Covoiturage 3 pers. | 73 | 3 passagers | 218/3 |
| Covoiturage 4 pers. | 54.5 | 4 passagers | 218/4 |
| Taxi | 218 | 1 passager | Comme voiture individuelle |
| VTC partagé | 109 | 2 passagers | Moyenne |

### Deux-Roues Motorisés
| Mode | Émission (g CO2/km) | Notes |
|------|---------------------|-------|
| Scooter thermique | 113 | 50-125cc |
| Moto | 187 | > 125cc |

### Transport Aérien
| Mode | Émission (g CO2/km) | Distance | Notes |
|------|---------------------|----------|-------|
| Avion court-courrier | 258 | < 1000 km | Consommation élevée décollage/atterrissage |
| Avion moyen-courrier | 187 | 1000-3000 km | |
| Avion long-courrier | 152 | > 3000 km | Meilleure efficacité |

## Facteurs d'Ajustement

### Taux d'Occupation Réel
Les émissions varient selon le remplissage :
- **Très peu rempli (< 30%)** : ×1.3 (émissions/passager plus élevées)
- **Bien rempli (> 70%)** : ×0.8 (émissions/passager plus faibles)

### Mix Électrique par Pays
| Pays | g CO2/kWh | Notes |
|------|-----------|-------|
| France | 60 | Nucléaire 70%, renouvelables 25% |
| Allemagne | 380 | Charbon important |
| Europe (moyenne) | 275 | Mix varié |
| Norvège | 20 | Quasi 100% hydraulique |
| Pologne | 650 | Charbon dominant |

### Amortissement Matériel
Émissions liées à la fabrication, transport, et recyclage :
- **Vélo électrique** : +1.0 g CO2/km
- **Trottinette électrique** : +3.0 g CO2/km
- **Voiture électrique** : +5.0 g CO2/km (batterie importante)

## Comparaisons

### Impact d'un Trajet Paris-Lyon (450 km)
| Mode | Émissions totales | Équivalent arbres* |
|------|-------------------|-------------------|
| TGV | 1.4 kg CO2 | 0.06 arbre/an |
| Voiture seul | 98 kg CO2 | 3.9 arbres/an |
| Avion | 116 kg CO2 | 4.6 arbres/an |

*Un arbre absorbe environ 25 kg CO2/an

### Équivalences
- **1 tonne CO2** = 4000 km en voiture thermique seul
- **1 tonne CO2** = 312 000 km en TGV
- **1 tonne CO2** = 250 000 km en métro

## Références Bibliographiques

1. ADEME (2024). "Base Carbone - Données publiques d'émissions"
2. SNCF (2023). "Bilan carbone des trains"
3. RATP (2023). "Empreinte carbone du réseau francilien"
4. European Environment Agency (2024). "Transport and Environment Report"

## Mises à Jour
- **Janvier 2025** : Dernière mise à jour des données ADEME
- Mix électrique FR mis à jour trimestriellement (RTE)
- Facteurs d'occupation mis à jour annuellement

## Notes Importantes

⚠️ **Attention** : Ces valeurs sont des moyennes. Les émissions réelles varient selon :
- La technologie exacte du véhicule
- Le style de conduite
- Les conditions de trafic
- La géographie (relief)
- Les conditions météorologiques
