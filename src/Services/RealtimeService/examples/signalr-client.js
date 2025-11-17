// Node.js SignalR Client Example for RealtimeService
// Install: npm install @microsoft/signalr

const signalR = require("@microsoft/signalr");

// Configuration
const HUB_URL = "http://localhost:5050/hubs/realtime";
const ROUTE_ID = "123"; // Change to your route ID

// Create connection
const connection = new signalR.HubConnectionBuilder()
    .withUrl(HUB_URL)
    .withAutomaticReconnect()
    .configureLogging(signalR.LogLevel.Information)
    .build();

// Event handlers
connection.on("InitialData", (data) => {
    console.log("📦 Initial Data Received:");
    console.log(`  Trip Updates: ${data.TripUpdates?.length || 0}`);
    console.log(`  Vehicle Positions: ${data.VehiclePositions?.length || 0}`);
    console.log(`  Alerts: ${data.Alerts?.length || 0}`);
    console.log(JSON.stringify(data, null, 2));
});

connection.on("TripUpdate", (tripUpdate) => {
    console.log("🚆 Trip Update Received:");
    console.log(`  Trip ID: ${tripUpdate.tripId}`);
    console.log(`  Route ID: ${tripUpdate.routeId}`);
    console.log(`  Schedule Relationship: ${tripUpdate.scheduleRelationship}`);
    console.log(`  Stop Updates: ${tripUpdate.stopTimeUpdates?.length || 0}`);

    if (tripUpdate.stopTimeUpdates && tripUpdate.stopTimeUpdates.length > 0) {
        const firstStop = tripUpdate.stopTimeUpdates[0];
        if (firstStop.departure?.delay) {
            const delayMinutes = Math.round(firstStop.departure.delay / 60);
            console.log(`  Delay: ${delayMinutes} minutes`);
        }
    }
});

connection.on("VehiclePositionUpdate", (vehiclePosition) => {
    console.log("📍 Vehicle Position Update:");
    console.log(`  Vehicle ID: ${vehiclePosition.vehicleId}`);
    console.log(`  Route ID: ${vehiclePosition.routeId}`);
    console.log(`  Position: ${vehiclePosition.position.latitude}, ${vehiclePosition.position.longitude}`);
    if (vehiclePosition.position.bearing) {
        console.log(`  Bearing: ${vehiclePosition.position.bearing}°`);
    }
    if (vehiclePosition.occupancyStatus) {
        console.log(`  Occupancy: ${vehiclePosition.occupancyStatus}`);
    }
});

connection.on("AlertUpdate", (alert) => {
    console.log("⚠️  Service Alert:");
    console.log(`  Alert ID: ${alert.id}`);
    console.log(`  Severity: ${alert.severity}`);
    if (alert.headerText && alert.headerText.length > 0) {
        console.log(`  Header: ${alert.headerText[0].text}`);
    }
    if (alert.descriptionText && alert.descriptionText.length > 0) {
        console.log(`  Description: ${alert.descriptionText[0].text}`);
    }
    console.log(`  Affected Routes: ${alert.informedEntities?.map(e => e.routeId).filter(Boolean).join(", ") || "N/A"}`);
});

// Connection lifecycle
connection.onreconnecting((error) => {
    console.log("🔄 Reconnecting...", error?.message);
});

connection.onreconnected((connectionId) => {
    console.log("✅ Reconnected with ID:", connectionId);
    // Re-subscribe to route
    subscribeToRoute(ROUTE_ID);
});

connection.onclose((error) => {
    console.log("❌ Connection closed", error?.message);
});

// Helper functions
async function subscribeToRoute(routeId) {
    try {
        await connection.invoke("SubscribeToRoute", routeId);
        console.log(`✅ Subscribed to route: ${routeId}`);
    } catch (err) {
        console.error("❌ Subscribe error:", err);
    }
}

async function subscribeToVehicle(vehicleId) {
    try {
        await connection.invoke("SubscribeToVehicle", vehicleId);
        console.log(`✅ Subscribed to vehicle: ${vehicleId}`);
    } catch (err) {
        console.error("❌ Subscribe error:", err);
    }
}

async function subscribeToArea(minLat, minLon, maxLat, maxLon) {
    try {
        await connection.invoke("SubscribeToArea", minLat, minLon, maxLat, maxLon);
        console.log(`✅ Subscribed to area: [${minLat},${minLon}] to [${maxLat},${maxLon}]`);
    } catch (err) {
        console.error("❌ Subscribe error:", err);
    }
}

// Start connection
async function start() {
    try {
        console.log("🔌 Connecting to SignalR hub...");
        await connection.start();
        console.log("✅ Connected to RealtimeService SignalR Hub");

        // Subscribe to route
        await subscribeToRoute(ROUTE_ID);

        // Example: Subscribe to a vehicle
        // await subscribeToVehicle("vehicle_123");

        // Example: Subscribe to Paris area
        // await subscribeToArea(48.8, 2.2, 48.9, 2.4);

        console.log("\n📡 Listening for real-time updates... (Press Ctrl+C to exit)\n");

    } catch (err) {
        console.error("❌ Connection error:", err);
        setTimeout(start, 5000);
    }
}

// Graceful shutdown
process.on("SIGINT", async () => {
    console.log("\n👋 Shutting down...");
    await connection.stop();
    process.exit(0);
});

// Start the client
start();
