using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

Console.OutputEncoding = Encoding.UTF8;

UI.PrintSystem("=== UDP Чат ===");

int localPort = UI.ReadInt("Ваш локальный порт (например, 5001): ");
int remotePort = UI.ReadInt("Порт собеседника (например, 5002): ");
string ipStr = UI.ReadString("IP собеседника (Enter = 127.0.0.1): ", "127.0.0.1");

if (!IPAddress.TryParse(ipStr, out var remoteIp))
{
    UI.PrintError($"Некорректный IP-адрес: {ipStr}");
    return;
}

using var udpClient = new UdpClient();
udpClient.Client.Bind(new IPEndPoint(IPAddress.Any, localPort));
var remoteEndPoint = new IPEndPoint(remoteIp, remotePort);

UI.PrintSystem($"Слушаю порт {localPort}, отправляю на {remoteEndPoint}");
UI.PrintInfo("Введите сообщение (/exit для выхода):");

using var cts = new CancellationTokenSource();

var receiveThread = new Thread(() => ReceiveLoop(udpClient, cts.Token))
{
    IsBackground = true
};
receiveThread.Start();

try
{
    while (true)
    {
        string? input = UI.ReadLine("> ");
        if (input is null || input.Trim() == "/exit")
            break;
        if (string.IsNullOrWhiteSpace(input))
            continue;

        byte[] data = Encoding.UTF8.GetBytes(input);
        try
        {
            udpClient.Send(data, data.Length, remoteEndPoint);
            UI.PrintSent(input);
        }
        catch (SocketException ex)
        {
            UI.PrintError($"Ошибка отправки (сокет): {ex.Message}");
        }
        catch (ObjectDisposedException)
        {
            break;
        }
        catch (Exception ex)
        {
            UI.PrintError($"Ошибка отправки: {ex.Message}");
        }
    }
}
finally
{
    cts.Cancel();
    udpClient.Close();
}

UI.PrintSystem("Выход.");

static void ReceiveLoop(UdpClient client, CancellationToken token)
{
    IPEndPoint? senderEndPoint = null;

    while (!token.IsCancellationRequested)
    {
        try
        {
            byte[] buffer = client.Receive(ref senderEndPoint!);
            string text = Encoding.UTF8.GetString(buffer);
            UI.PrintIncoming("Собеседник", text);
        }
        catch (SocketException ex)
        {
            if (token.IsCancellationRequested || ex.SocketErrorCode == SocketError.Interrupted)
                break;

            UI.PrintError($"Ошибка приёма (сокет): {ex.Message}");
        }
        catch (ObjectDisposedException)
        {
            break;
        }
        catch (Exception ex)
        {
            if (token.IsCancellationRequested)
                break;

            UI.PrintError($"Ошибка приёма: {ex.Message}");
            break;
        }
    }
}
