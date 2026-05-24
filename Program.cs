using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

var deviceId = 1;
var wsUrl = "wss://bluehome-backend.onrender.com/ws/device";

using var socket = new ClientWebSocket();

await socket.ConnectAsync(new Uri(wsUrl), CancellationToken.None);

Console.WriteLine($"Connected as device {deviceId}");

var register = new
{
    type = "register",
    deviceId = deviceId
};

await Send(socket, register);

var state = new DeviceState();

_ = Task.Run(async () =>
{
    var buffer = new byte[4096];

    try
    {
        while (socket.State == WebSocketState.Open)
        {
            var result = await socket.ReceiveAsync(buffer, CancellationToken.None);

            if (result.MessageType == WebSocketMessageType.Close)
                break;

            var json = Encoding.UTF8.GetString(buffer, 0, result.Count);

            var msg = JsonSerializer.Deserialize<DeviceMessage>(json);

            if (msg == null)
                continue;

            HandleCommand(msg, state);
            PrintState(state);
        }
    }
    catch (WebSocketException)
    {
        Console.WriteLine("WebSocket closed by server");
    }
});

Console.WriteLine("Listening...");

Console.ReadLine();

async Task Send(ClientWebSocket socket, object obj)
{
    var json = JsonSerializer.Serialize(obj);
    var bytes = Encoding.UTF8.GetBytes(json);

    await socket.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None);
}

void HandleCommand(DeviceMessage msg, DeviceState state)
{
    switch (msg.Type)
    {
        case "lamp_on":
            state.IsOn = true;
            break;

        case "lamp_off":
            state.IsOn = false;
            break;

        case "brightness_set":
            state.Brightness = msg.Value ?? 0;
            break;
    }
}

void PrintState(DeviceState state)
{
    Console.Clear();
    Console.WriteLine("=== BLUEHOME DEVICE ===");
    Console.WriteLine($"Power: {(state.IsOn ? "ON" : "OFF")}");
    Console.WriteLine($"Brightness: {state.Brightness}%");
}

class DeviceState
{
    public bool IsOn { get; set; }
    public int Brightness { get; set; } = 50;
}

class DeviceMessage
{
    public string Type { get; set; } = null!;
    public int DeviceId { get; set; }
    public int? Value { get; set; }
}