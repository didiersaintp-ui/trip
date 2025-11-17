/**
 * Bookings Slice
 */

import {createSlice, createAsyncThunk} from '@reduxjs/toolkit';
import {Booking} from '@types/booking.types';
import {bookingApi} from '@services/api/booking.api';

interface BookingsState {
  items: Booking[];
  currentBooking: Booking | null;
  isLoading: boolean;
  error: string | null;
}

const initialState: BookingsState = {
  items: [],
  currentBooking: null,
  isLoading: false,
  error: null,
};

export const fetchBookings = createAsyncThunk('bookings/fetch', async () => {
  return await bookingApi.listBookings();
});

export const createBooking = createAsyncThunk('bookings/create', async (data: any) => {
  return await bookingApi.createBooking(data);
});

const bookingsSlice = createSlice({
  name: 'bookings',
  initialState,
  reducers: {
    clearBookings: state => {
      state.items = [];
      state.currentBooking = null;
    },
  },
  extraReducers: builder => {
    builder
      .addCase(fetchBookings.pending, state => {
        state.isLoading = true;
      })
      .addCase(fetchBookings.fulfilled, (state, action) => {
        state.isLoading = false;
        state.items = action.payload;
      })
      .addCase(fetchBookings.rejected, (state, action) => {
        state.isLoading = false;
        state.error = action.error.message || 'Failed to fetch bookings';
      })
      .addCase(createBooking.fulfilled, (state, action) => {
        state.currentBooking = action.payload;
        state.items.push(action.payload);
      });
  },
});

export const {clearBookings} = bookingsSlice.actions;
export default bookingsSlice.reducer;
