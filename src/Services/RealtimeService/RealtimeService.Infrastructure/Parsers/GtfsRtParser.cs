using Google.Protobuf;
using RealtimeService.Domain.Entities;
using TransitRealtime;

namespace RealtimeService.Infrastructure.Parsers;

/// <summary>
/// Parser for GTFS-Realtime Protocol Buffer feeds
/// </summary>
public class GtfsRtParser
{
    /// <summary>
    /// Parses a GTFS-RT feed message into domain entities
    /// </summary>
    public ParsedRealtimeData ParseFeedMessage(byte[] feedData)
    {
        var feedMessage = FeedMessage.Parser.ParseFrom(feedData);
        var result = new ParsedRealtimeData
        {
            Timestamp = feedMessage.Header.Timestamp
        };

        foreach (var entity in feedMessage.Entity)
        {
            if (entity.HasTripUpdate)
            {
                var tripUpdate = ParseTripUpdate(entity.TripUpdate, feedMessage.Header.Timestamp);
                if (tripUpdate != null)
                {
                    result.TripUpdates.Add(tripUpdate);
                }
            }

            if (entity.HasVehicle)
            {
                var vehiclePosition = ParseVehiclePosition(entity.Vehicle, feedMessage.Header.Timestamp);
                if (vehiclePosition != null)
                {
                    result.VehiclePositions.Add(vehiclePosition);
                }
            }

            if (entity.HasAlert)
            {
                var alert = ParseAlert(entity.Alert, feedMessage.Header.Timestamp);
                if (alert != null)
                {
                    result.Alerts.Add(alert);
                }
            }
        }

        return result;
    }

    private TripUpdate? ParseTripUpdate(TransitRealtime.TripUpdate gtfsTripUpdate, ulong timestamp)
    {
        if (!gtfsTripUpdate.HasTrip || string.IsNullOrEmpty(gtfsTripUpdate.Trip.TripId))
            return null;

        var tripUpdate = new TripUpdate
        {
            TripId = gtfsTripUpdate.Trip.TripId,
            RouteId = gtfsTripUpdate.Trip.HasRouteId ? gtfsTripUpdate.Trip.RouteId : string.Empty,
            DirectionId = gtfsTripUpdate.Trip.HasDirectionId ? (int?)gtfsTripUpdate.Trip.DirectionId : null,
            StartDate = gtfsTripUpdate.Trip.HasStartDate ? gtfsTripUpdate.Trip.StartDate : string.Empty,
            StartTime = gtfsTripUpdate.Trip.HasStartTime ? gtfsTripUpdate.Trip.StartTime : null,
            ScheduleRelationship = gtfsTripUpdate.Trip.HasScheduleRelationship
                ? gtfsTripUpdate.Trip.ScheduleRelationship.ToString()
                : "SCHEDULED",
            VehicleId = gtfsTripUpdate.HasVehicle && gtfsTripUpdate.Vehicle.HasId
                ? gtfsTripUpdate.Vehicle.Id
                : null,
            Timestamp = (long)timestamp,
            Source = "GTFS-RT"
        };

        foreach (var stopTimeUpdate in gtfsTripUpdate.StopTimeUpdate)
        {
            var stu = new StopTimeUpdate
            {
                StopSequence = stopTimeUpdate.HasStopSequence ? (int)stopTimeUpdate.StopSequence : 0,
                StopId = stopTimeUpdate.HasStopId ? stopTimeUpdate.StopId : string.Empty,
                ScheduleRelationship = stopTimeUpdate.HasScheduleRelationship
                    ? stopTimeUpdate.ScheduleRelationship.ToString()
                    : "SCHEDULED"
            };

            if (stopTimeUpdate.HasArrival)
            {
                stu.Arrival = new StopTimeEvent
                {
                    Delay = stopTimeUpdate.Arrival.HasDelay ? stopTimeUpdate.Arrival.Delay : null,
                    Time = stopTimeUpdate.Arrival.HasTime ? stopTimeUpdate.Arrival.Time : null,
                    Uncertainty = stopTimeUpdate.Arrival.HasUncertainty ? stopTimeUpdate.Arrival.Uncertainty : null
                };
            }

            if (stopTimeUpdate.HasDeparture)
            {
                stu.Departure = new StopTimeEvent
                {
                    Delay = stopTimeUpdate.Departure.HasDelay ? stopTimeUpdate.Departure.Delay : null,
                    Time = stopTimeUpdate.Departure.HasTime ? stopTimeUpdate.Departure.Time : null,
                    Uncertainty = stopTimeUpdate.Departure.HasUncertainty ? stopTimeUpdate.Departure.Uncertainty : null
                };
            }

            tripUpdate.StopTimeUpdates.Add(stu);
        }

        return tripUpdate;
    }

    private VehiclePosition? ParseVehiclePosition(TransitRealtime.VehiclePosition gtfsVehicle, ulong timestamp)
    {
        if (!gtfsVehicle.HasVehicle || string.IsNullOrEmpty(gtfsVehicle.Vehicle.Id))
            return null;

        var vehiclePosition = new VehiclePosition
        {
            VehicleId = gtfsVehicle.Vehicle.Id,
            VehicleLabel = gtfsVehicle.Vehicle.HasLabel ? gtfsVehicle.Vehicle.Label : null,
            LicensePlate = gtfsVehicle.Vehicle.HasLicensePlate ? gtfsVehicle.Vehicle.LicensePlate : null,
            Timestamp = (long)timestamp,
            Source = "GTFS-RT"
        };

        if (gtfsVehicle.HasTrip)
        {
            vehiclePosition.TripId = gtfsVehicle.Trip.HasTripId ? gtfsVehicle.Trip.TripId : null;
            vehiclePosition.RouteId = gtfsVehicle.Trip.HasRouteId ? gtfsVehicle.Trip.RouteId : null;
            vehiclePosition.DirectionId = gtfsVehicle.Trip.HasDirectionId ? (int?)gtfsVehicle.Trip.DirectionId : null;
            vehiclePosition.StartDate = gtfsVehicle.Trip.HasStartDate ? gtfsVehicle.Trip.StartDate : null;
            vehiclePosition.StartTime = gtfsVehicle.Trip.HasStartTime ? gtfsVehicle.Trip.StartTime : null;
        }

        if (gtfsVehicle.HasPosition)
        {
            vehiclePosition.Position = new Position
            {
                Latitude = gtfsVehicle.Position.Latitude,
                Longitude = gtfsVehicle.Position.Longitude,
                Bearing = gtfsVehicle.Position.HasBearing ? gtfsVehicle.Position.Bearing : null,
                Odometer = gtfsVehicle.Position.HasOdometer ? gtfsVehicle.Position.Odometer : null,
                Speed = gtfsVehicle.Position.HasSpeed ? gtfsVehicle.Position.Speed : null
            };
        }

        vehiclePosition.CurrentStopSequence = gtfsVehicle.HasCurrentStopSequence ? (int?)gtfsVehicle.CurrentStopSequence : null;
        vehiclePosition.CurrentStopId = gtfsVehicle.HasStopId ? gtfsVehicle.StopId : null;
        vehiclePosition.CurrentStatus = gtfsVehicle.HasCurrentStatus ? gtfsVehicle.CurrentStatus.ToString() : null;
        vehiclePosition.CongestionLevel = gtfsVehicle.HasCongestionLevel ? gtfsVehicle.CongestionLevel.ToString() : null;
        vehiclePosition.OccupancyStatus = gtfsVehicle.HasOccupancyStatus ? gtfsVehicle.OccupancyStatus.ToString() : null;
        vehiclePosition.OccupancyPercentage = gtfsVehicle.HasOccupancyPercentage ? gtfsVehicle.OccupancyPercentage : null;

        return vehiclePosition;
    }

    private Alert? ParseAlert(TransitRealtime.Alert gtfsAlert, ulong timestamp)
    {
        var alert = new Alert
        {
            Timestamp = (long)timestamp,
            Source = "GTFS-RT",
            Cause = gtfsAlert.HasCause ? gtfsAlert.Cause.ToString() : null,
            Effect = gtfsAlert.HasEffect ? gtfsAlert.Effect.ToString() : null,
            Severity = gtfsAlert.HasSeverityLevel ? MapSeverityLevel(gtfsAlert.SeverityLevel) : "INFO"
        };

        if (gtfsAlert.HasHeaderText)
        {
            foreach (var translation in gtfsAlert.HeaderText.Translation)
            {
                alert.HeaderText.Add(new TranslatedString
                {
                    Language = translation.HasLanguage ? translation.Language : "en",
                    Text = translation.Text
                });
            }
        }

        if (gtfsAlert.HasDescriptionText)
        {
            foreach (var translation in gtfsAlert.DescriptionText.Translation)
            {
                alert.DescriptionText.Add(new TranslatedString
                {
                    Language = translation.HasLanguage ? translation.Language : "en",
                    Text = translation.Text
                });
            }
        }

        if (gtfsAlert.HasUrl)
        {
            alert.Url = new List<TranslatedString>();
            foreach (var translation in gtfsAlert.Url.Translation)
            {
                alert.Url.Add(new TranslatedString
                {
                    Language = translation.HasLanguage ? translation.Language : "en",
                    Text = translation.Text
                });
            }
        }

        foreach (var activePeriod in gtfsAlert.ActivePeriod)
        {
            alert.ActivePeriods.Add(new Domain.Entities.TimeRange
            {
                Start = activePeriod.HasStart ? (long?)activePeriod.Start : null,
                End = activePeriod.HasEnd ? (long?)activePeriod.End : null
            });
        }

        foreach (var informedEntity in gtfsAlert.InformedEntity)
        {
            alert.InformedEntities.Add(new EntitySelector
            {
                AgencyId = informedEntity.HasAgencyId ? informedEntity.AgencyId : null,
                RouteId = informedEntity.HasRouteId ? informedEntity.RouteId : null,
                RouteType = informedEntity.HasRouteType ? informedEntity.RouteType : null,
                TripId = informedEntity.HasTrip && informedEntity.Trip.HasTripId ? informedEntity.Trip.TripId : null,
                StopId = informedEntity.HasStopId ? informedEntity.StopId : null,
                DirectionId = informedEntity.HasTrip && informedEntity.Trip.HasDirectionId
                    ? (int?)informedEntity.Trip.DirectionId
                    : null
            });
        }

        return alert;
    }

    private string MapSeverityLevel(TransitRealtime.Alert.Types.SeverityLevel severityLevel)
    {
        return severityLevel switch
        {
            TransitRealtime.Alert.Types.SeverityLevel.Info => "INFO",
            TransitRealtime.Alert.Types.SeverityLevel.Warning => "WARNING",
            TransitRealtime.Alert.Types.SeverityLevel.Severe => "SEVERE",
            _ => "INFO"
        };
    }
}

/// <summary>
/// Result of parsing a GTFS-RT feed
/// </summary>
public class ParsedRealtimeData
{
    public ulong Timestamp { get; set; }
    public List<TripUpdate> TripUpdates { get; set; } = new();
    public List<VehiclePosition> VehiclePositions { get; set; } = new();
    public List<Alert> Alerts { get; set; } = new();
}
