using System.Xml.Linq;
using RealtimeService.Domain.Entities;

namespace RealtimeService.Infrastructure.Parsers;

/// <summary>
/// Parser for SIRI XML feeds (used by IDFM and other European transit agencies)
/// </summary>
public class SiriParser
{
    private static readonly XNamespace SiriNs = "http://www.siri.org.uk/siri";

    /// <summary>
    /// Parses a SIRI XML feed into domain entities
    /// </summary>
    public ParsedRealtimeData ParseSiriXml(string xmlContent)
    {
        var result = new ParsedRealtimeData
        {
            Timestamp = (ulong)DateTimeOffset.UtcNow.ToUnixTimeSeconds()
        };

        var doc = XDocument.Parse(xmlContent);

        // Parse EstimatedTimetable (trip updates)
        ParseEstimatedTimetable(doc, result);

        // Parse VehicleMonitoring (vehicle positions)
        ParseVehicleMonitoring(doc, result);

        // Parse GeneralMessage (alerts/situations)
        ParseGeneralMessage(doc, result);

        // Parse SituationExchange (service alerts)
        ParseSituationExchange(doc, result);

        return result;
    }

    private void ParseEstimatedTimetable(XDocument doc, ParsedRealtimeData result)
    {
        var estimatedJourneys = doc.Descendants(SiriNs + "EstimatedVehicleJourney");

        foreach (var journey in estimatedJourneys)
        {
            try
            {
                var tripUpdate = new TripUpdate
                {
                    Source = "SIRI",
                    Timestamp = (long)result.Timestamp
                };

                // Extract trip identifiers
                var lineRef = journey.Element(SiriNs + "LineRef")?.Value;
                var datedVehicleJourneyRef = journey.Element(SiriNs + "DatedVehicleJourneyRef")?.Value;
                var directionRef = journey.Element(SiriNs + "DirectionRef")?.Value;

                tripUpdate.RouteId = lineRef ?? string.Empty;
                tripUpdate.TripId = datedVehicleJourneyRef ?? Guid.NewGuid().ToString();
                tripUpdate.DirectionId = int.TryParse(directionRef, out var dir) ? dir : null;

                // Extract origin/destination departure time
                var originAimedDepartureTime = journey.Element(SiriNs + "OriginAimedDepartureTime")?.Value;
                if (DateTime.TryParse(originAimedDepartureTime, out var departureTime))
                {
                    tripUpdate.StartDate = departureTime.ToString("yyyyMMdd");
                    tripUpdate.StartTime = departureTime.ToString("HH:mm:ss");
                }

                // Extract vehicle reference
                var vehicleRef = journey.Element(SiriNs + "VehicleRef")?.Value;
                tripUpdate.VehicleId = vehicleRef;

                // Parse call stops (stop time updates)
                ParseEstimatedCalls(journey, tripUpdate);
                ParseRecordedCalls(journey, tripUpdate);

                if (tripUpdate.StopTimeUpdates.Any())
                {
                    result.TripUpdates.Add(tripUpdate);
                }
            }
            catch (Exception ex)
            {
                // Log parsing error but continue
                Console.WriteLine($"Error parsing SIRI EstimatedVehicleJourney: {ex.Message}");
            }
        }
    }

    private void ParseEstimatedCalls(XElement journey, TripUpdate tripUpdate)
    {
        var estimatedCalls = journey.Descendants(SiriNs + "EstimatedCall");

        foreach (var call in estimatedCalls)
        {
            var stopPointRef = call.Element(SiriNs + "StopPointRef")?.Value;
            var order = call.Element(SiriNs + "Order")?.Value;

            if (string.IsNullOrEmpty(stopPointRef)) continue;

            var stopTimeUpdate = new StopTimeUpdate
            {
                StopId = stopPointRef,
                StopSequence = int.TryParse(order, out var seq) ? seq : 0
            };

            // Parse arrival
            var aimedArrivalTime = call.Element(SiriNs + "AimedArrivalTime")?.Value;
            var expectedArrivalTime = call.Element(SiriNs + "ExpectedArrivalTime")?.Value;

            if (DateTime.TryParse(aimedArrivalTime, out var aimed) &&
                DateTime.TryParse(expectedArrivalTime, out var expected))
            {
                var delay = (int)(expected - aimed).TotalSeconds;
                stopTimeUpdate.Arrival = new StopTimeEvent
                {
                    Delay = delay,
                    Time = ((DateTimeOffset)expected).ToUnixTimeSeconds()
                };
            }

            // Parse departure
            var aimedDepartureTime = call.Element(SiriNs + "AimedDepartureTime")?.Value;
            var expectedDepartureTime = call.Element(SiriNs + "ExpectedDepartureTime")?.Value;

            if (DateTime.TryParse(aimedDepartureTime, out var aimedDep) &&
                DateTime.TryParse(expectedDepartureTime, out var expectedDep))
            {
                var delay = (int)(expectedDep - aimedDep).TotalSeconds;
                stopTimeUpdate.Departure = new StopTimeEvent
                {
                    Delay = delay,
                    Time = ((DateTimeOffset)expectedDep).ToUnixTimeSeconds()
                };
            }

            tripUpdate.StopTimeUpdates.Add(stopTimeUpdate);
        }
    }

    private void ParseRecordedCalls(XElement journey, TripUpdate tripUpdate)
    {
        var recordedCalls = journey.Descendants(SiriNs + "RecordedCall");

        foreach (var call in recordedCalls)
        {
            var stopPointRef = call.Element(SiriNs + "StopPointRef")?.Value;
            var order = call.Element(SiriNs + "Order")?.Value;

            if (string.IsNullOrEmpty(stopPointRef)) continue;

            var stopTimeUpdate = new StopTimeUpdate
            {
                StopId = stopPointRef,
                StopSequence = int.TryParse(order, out var seq) ? seq : 0
            };

            // Parse actual times for recorded calls
            var actualArrivalTime = call.Element(SiriNs + "ActualArrivalTime")?.Value;
            var actualDepartureTime = call.Element(SiriNs + "ActualDepartureTime")?.Value;

            if (DateTime.TryParse(actualArrivalTime, out var arrival))
            {
                stopTimeUpdate.Arrival = new StopTimeEvent
                {
                    Time = ((DateTimeOffset)arrival).ToUnixTimeSeconds(),
                    Delay = 0 // Actual time, no delay info available
                };
            }

            if (DateTime.TryParse(actualDepartureTime, out var departure))
            {
                stopTimeUpdate.Departure = new StopTimeEvent
                {
                    Time = ((DateTimeOffset)departure).ToUnixTimeSeconds(),
                    Delay = 0
                };
            }

            tripUpdate.StopTimeUpdates.Add(stopTimeUpdate);
        }
    }

    private void ParseVehicleMonitoring(XDocument doc, ParsedRealtimeData result)
    {
        var vehicleActivities = doc.Descendants(SiriNs + "VehicleActivity");

        foreach (var activity in vehicleActivities)
        {
            try
            {
                var monitoredVehicleJourney = activity.Element(SiriNs + "MonitoredVehicleJourney");
                if (monitoredVehicleJourney == null) continue;

                var vehicleRef = monitoredVehicleJourney.Element(SiriNs + "VehicleRef")?.Value;
                if (string.IsNullOrEmpty(vehicleRef)) continue;

                var vehiclePosition = new VehiclePosition
                {
                    VehicleId = vehicleRef,
                    Source = "SIRI",
                    Timestamp = (long)result.Timestamp
                };

                // Extract trip information
                var lineRef = monitoredVehicleJourney.Element(SiriNs + "LineRef")?.Value;
                var directionRef = monitoredVehicleJourney.Element(SiriNs + "DirectionRef")?.Value;
                var datedVehicleJourneyRef = monitoredVehicleJourney.Element(SiriNs + "FramedVehicleJourneyRef")
                    ?.Element(SiriNs + "DatedVehicleJourneyRef")?.Value;

                vehiclePosition.RouteId = lineRef;
                vehiclePosition.TripId = datedVehicleJourneyRef;
                vehiclePosition.DirectionId = int.TryParse(directionRef, out var dir) ? dir : null;

                // Extract position
                var vehicleLocation = monitoredVehicleJourney.Element(SiriNs + "VehicleLocation");
                if (vehicleLocation != null)
                {
                    var longitude = vehicleLocation.Element(SiriNs + "Longitude")?.Value;
                    var latitude = vehicleLocation.Element(SiriNs + "Latitude")?.Value;

                    if (double.TryParse(latitude, out var lat) && double.TryParse(longitude, out var lon))
                    {
                        vehiclePosition.Position = new Position
                        {
                            Latitude = lat,
                            Longitude = lon
                        };
                    }
                }

                // Extract bearing
                var bearing = monitoredVehicleJourney.Element(SiriNs + "Bearing")?.Value;
                if (float.TryParse(bearing, out var bearingValue))
                {
                    vehiclePosition.Position.Bearing = bearingValue;
                }

                // Extract occupancy
                var occupancy = monitoredVehicleJourney.Element(SiriNs + "Occupancy")?.Value;
                vehiclePosition.OccupancyStatus = occupancy;

                result.VehiclePositions.Add(vehiclePosition);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error parsing SIRI VehicleActivity: {ex.Message}");
            }
        }
    }

    private void ParseGeneralMessage(XDocument doc, ParsedRealtimeData result)
    {
        var generalMessages = doc.Descendants(SiriNs + "GeneralMessage");

        foreach (var message in generalMessages)
        {
            try
            {
                var infoMessage = message.Element(SiriNs + "InfoMessage");
                if (infoMessage == null) continue;

                var alert = new Alert
                {
                    Source = "SIRI",
                    Timestamp = (long)result.Timestamp,
                    ExternalId = message.Element(SiriNs + "RecordedAtTime")?.Value
                };

                // Parse message content
                var content = infoMessage.Descendants(SiriNs + "MessageText").FirstOrDefault();
                if (content != null)
                {
                    alert.HeaderText.Add(new TranslatedString
                    {
                        Language = "fr", // Default for SIRI IDFM
                        Text = content.Value
                    });
                }

                result.Alerts.Add(alert);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error parsing SIRI GeneralMessage: {ex.Message}");
            }
        }
    }

    private void ParseSituationExchange(XDocument doc, ParsedRealtimeData result)
    {
        var situations = doc.Descendants(SiriNs + "PtSituationElement");

        foreach (var situation in situations)
        {
            try
            {
                var alert = new Alert
                {
                    Source = "SIRI",
                    Timestamp = (long)result.Timestamp,
                    ExternalId = situation.Element(SiriNs + "SituationNumber")?.Value
                };

                // Parse summary
                var summary = situation.Element(SiriNs + "Summary")?.Value;
                if (!string.IsNullOrEmpty(summary))
                {
                    alert.HeaderText.Add(new TranslatedString { Language = "fr", Text = summary });
                }

                // Parse description
                var description = situation.Element(SiriNs + "Description")?.Value;
                if (!string.IsNullOrEmpty(description))
                {
                    alert.DescriptionText.Add(new TranslatedString { Language = "fr", Text = description });
                }

                // Parse severity
                var severity = situation.Element(SiriNs + "Severity")?.Value;
                alert.Severity = MapSiriSeverity(severity);

                // Parse validity period
                var validityPeriod = situation.Element(SiriNs + "ValidityPeriod");
                if (validityPeriod != null)
                {
                    var startTime = validityPeriod.Element(SiriNs + "StartTime")?.Value;
                    var endTime = validityPeriod.Element(SiriNs + "EndTime")?.Value;

                    alert.ActivePeriods.Add(new Domain.Entities.TimeRange
                    {
                        Start = DateTime.TryParse(startTime, out var start)
                            ? ((DateTimeOffset)start).ToUnixTimeSeconds()
                            : null,
                        End = DateTime.TryParse(endTime, out var end)
                            ? ((DateTimeOffset)end).ToUnixTimeSeconds()
                            : null
                    });
                }

                // Parse affected lines
                var affects = situation.Element(SiriNs + "Affects");
                if (affects != null)
                {
                    var networks = affects.Descendants(SiriNs + "AffectedLine");
                    foreach (var network in networks)
                    {
                        var lineRef = network.Element(SiriNs + "LineRef")?.Value;
                        if (!string.IsNullOrEmpty(lineRef))
                        {
                            alert.InformedEntities.Add(new EntitySelector { RouteId = lineRef });
                        }
                    }
                }

                result.Alerts.Add(alert);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error parsing SIRI PtSituationElement: {ex.Message}");
            }
        }
    }

    private string MapSiriSeverity(string? severity)
    {
        return severity?.ToLowerInvariant() switch
        {
            "slight" => "INFO",
            "normal" => "WARNING",
            "severe" => "SEVERE",
            _ => "INFO"
        };
    }
}
