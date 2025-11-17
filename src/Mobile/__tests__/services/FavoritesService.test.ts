/**
 * FavoritesService Tests
 * Unit tests for favorites service
 */

import {favoritesService} from '@services/favorites/FavoritesService';
import {storage} from '@services/storage/asyncStorage';

jest.mock('@services/storage/asyncStorage');

describe('FavoritesService', () => {
  beforeEach(async () => {
    jest.clearAllMocks();
    (storage.getItem as jest.Mock).mockResolvedValue(null);
    await favoritesService.initialize();
  });

  describe('addPlace', () => {
    it('should add a favorite place', async () => {
      const location = {
        id: '1',
        name: 'Eiffel Tower',
        latitude: 48.8584,
        longitude: 2.2945,
      };

      const place = await favoritesService.addPlace(location, 'custom', 'Eiffel Tower');

      expect(place).toBeDefined();
      expect(place.name).toBe('Eiffel Tower');
      expect(place.type).toBe('custom');
      expect(storage.setItem).toHaveBeenCalled();
    });

    it('should replace existing home location when adding new home', async () => {
      const home1 = {
        id: '1',
        name: 'Old Home',
        latitude: 48.8566,
        longitude: 2.3522,
      };

      const home2 = {
        id: '2',
        name: 'New Home',
        latitude: 48.8700,
        longitude: 2.3100,
      };

      await favoritesService.addPlace(home1, 'home');
      await favoritesService.addPlace(home2, 'home');

      const places = favoritesService.getPlaces();
      const homePlace = places.find(p => p.type === 'home');

      expect(homePlace?.name).toBe('New Home');
      expect(places.filter(p => p.type === 'home')).toHaveLength(1);
    });
  });

  describe('getRouteSuggestions', () => {
    beforeEach(async () => {
      const home = {
        id: 'home',
        name: 'Home',
        latitude: 48.8566,
        longitude: 2.3522,
      };

      const work = {
        id: 'work',
        name: 'Work',
        latitude: 48.8700,
        longitude: 2.3100,
      };

      await favoritesService.addPlace(home, 'home');
      await favoritesService.addPlace(work, 'work');
    });

    it('should suggest home to work in morning hours', () => {
      // Mock morning time (8 AM)
      jest.spyOn(Date.prototype, 'getHours').mockReturnValue(8);

      const suggestions = favoritesService.getRouteSuggestions();

      expect(suggestions).toHaveLength(1);
      expect(suggestions[0].name).toBe('Home → Work');
    });

    it('should suggest work to home in evening hours', () => {
      // Mock evening time (6 PM)
      jest.spyOn(Date.prototype, 'getHours').mockReturnValue(18);

      const suggestions = favoritesService.getRouteSuggestions();

      expect(suggestions).toHaveLength(1);
      expect(suggestions[0].name).toBe('Work → Home');
    });
  });

  describe('isFavoritePlace', () => {
    it('should return true for favorite places within radius', async () => {
      const place = {
        id: '1',
        name: 'Louvre',
        latitude: 48.8606,
        longitude: 2.3376,
      };

      await favoritesService.addPlace(place);

      const nearbyPlace = {
        id: '2',
        name: 'Near Louvre',
        latitude: 48.8607, // Very close
        longitude: 2.3377,
      };

      expect(favoritesService.isFavoritePlace(nearbyPlace)).toBe(true);
    });

    it('should return false for places outside radius', async () => {
      const place = {
        id: '1',
        name: 'Louvre',
        latitude: 48.8606,
        longitude: 2.3376,
      };

      await favoritesService.addPlace(place);

      const farPlace = {
        id: '2',
        name: 'Far from Louvre',
        latitude: 48.9000, // Far away
        longitude: 2.4000,
      };

      expect(favoritesService.isFavoritePlace(farPlace)).toBe(false);
    });
  });
});
