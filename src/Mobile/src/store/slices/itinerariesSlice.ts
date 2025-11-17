/**
 * Itineraries Slice
 */

import {createSlice, createAsyncThunk, PayloadAction} from '@reduxjs/toolkit';
import {Itinerary, ItinerarySearchParams} from '@types/itinerary.types';
import {routingApi} from '@services/api/routing.api';

interface ItinerariesState {
  items: Itinerary[];
  selectedItinerary: Itinerary | null;
  isLoading: boolean;
  error: string | null;
}

const initialState: ItinerariesState = {
  items: [],
  selectedItinerary: null,
  isLoading: false,
  error: null,
};

export const searchItineraries = createAsyncThunk(
  'itineraries/search',
  async (params: ItinerarySearchParams) => {
    return await routingApi.searchItineraries(params);
  },
);

const itinerariesSlice = createSlice({
  name: 'itineraries',
  initialState,
  reducers: {
    selectItinerary: (state, action: PayloadAction<Itinerary>) => {
      state.selectedItinerary = action.payload;
    },
    clearItineraries: state => {
      state.items = [];
      state.selectedItinerary = null;
    },
  },
  extraReducers: builder => {
    builder
      .addCase(searchItineraries.pending, state => {
        state.isLoading = true;
        state.error = null;
      })
      .addCase(searchItineraries.fulfilled, (state, action) => {
        state.isLoading = false;
        state.items = action.payload;
      })
      .addCase(searchItineraries.rejected, (state, action) => {
        state.isLoading = false;
        state.error = action.error.message || 'Search failed';
      });
  },
});

export const {selectItinerary, clearItineraries} = itinerariesSlice.actions;
export default itinerariesSlice.reducer;
