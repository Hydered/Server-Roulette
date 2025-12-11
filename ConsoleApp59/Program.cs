using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

class Server
{
    private static readonly Random random = new Random();
    private static readonly int[] redNumbers = { 1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36 };
    private static readonly int[] blackNumbers = { 2, 4, 6, 8, 10, 11, 13, 15, 17, 20, 22, 24, 26, 28, 29, 31, 33, 35 };

    static void Main(string[] args)
    {
        StartServer();
        Console.ReadKey();
    }

    static void StartServer()
    {
        Socket serverSocket = null;
        try
        {
            serverSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

            IPAddress ipAddress = IPAddress.Parse("127.0.0.1");
            IPEndPoint localEndPoint = new IPEndPoint(ipAddress, 3000);
            serverSocket.Bind(localEndPoint);

            serverSocket.Listen(10);

            Console.WriteLine("Сервер запущен порт 3000");

            while (true)
            {
                Socket clientSocket = serverSocket.Accept();
                Console.WriteLine("Клиент подключен: " + clientSocket.RemoteEndPoint);

                Thread clientThread = new Thread(() => HandleClient(clientSocket));
                clientThread.Start();
            }
        }
        catch (SocketException ex)
        {
            Console.WriteLine("Ошибка сокета: " + ex.Message);
        }
        catch (Exception e)
        {
            Console.WriteLine("Ошибка: " + e.Message);
        }
        finally
        {
            if (serverSocket != null && serverSocket.Connected)
            {
                serverSocket.Shutdown(SocketShutdown.Both);
                serverSocket.Close();
            }
        }
    }

    static void HandleClient(Socket clientSocket)
    {
        byte[] buffer = new byte[1024];
        int bytesRead;

        try
        {
            SendMessage(clientSocket, "Рулетка");

            while (true)
            {
                SendMessage(clientSocket, "Выберите цвет:");
                SendMessage(clientSocket, "1. Красное");
                SendMessage(clientSocket, "2. Черное");
                SendMessage(clientSocket, "3. Зеленое (число 0)");

                bytesRead = clientSocket.Receive(buffer);
                if (bytesRead == 0) break;

                string colorChoice = Encoding.UTF8.GetString(buffer, 0, bytesRead).Trim().ToLower();

                if (colorChoice != "1" && colorChoice != "2" && colorChoice != "3")
                {
                    SendMessage(clientSocket, "Ошибка введите 1, 2 или 3");
                    continue;
                }

                int? chosenNumber = null;

                if (colorChoice == "3")
                {
                    chosenNumber = 0;
                }
                else
                {
                    SendMessage(clientSocket, "Ставить на число?");
                    SendMessage(clientSocket, "1. Да");
                    SendMessage(clientSocket, "2. Нет");

                    bytesRead = clientSocket.Receive(buffer);
                    if (bytesRead == 0) break;

                    string numberChoice = Encoding.UTF8.GetString(buffer, 0, bytesRead).Trim();

                    if (numberChoice == "1")
                    {
                        int[] availableNumbers;
                        string colorName;

                        if (colorChoice == "1")
                        {
                            availableNumbers = redNumbers;
                            colorName = "красные";
                        }
                        else
                        {
                            availableNumbers = blackNumbers;
                            colorName = "черные";
                        }

                        SendMessage(clientSocket, "Доступные " + colorName + " числа:");
                        SendMessage(clientSocket, string.Join(" ", availableNumbers));
                        SendMessage(clientSocket, "Введите число:");

                        bytesRead = clientSocket.Receive(buffer);
                        if (bytesRead == 0) break;

                        string numberInput = Encoding.UTF8.GetString(buffer, 0, bytesRead).Trim();

                        if (int.TryParse(numberInput, out int num))
                        {
                            bool isRedNumber = Array.IndexOf(redNumbers, num) >= 0;
                            bool isBlackNumber = Array.IndexOf(blackNumbers, num) >= 0;

                            if (colorChoice == "1" && isRedNumber)
                            {
                                chosenNumber = num;
                            }
                            else if (colorChoice == "2" && isBlackNumber)
                            {
                                chosenNumber = num;
                            }
                            else
                            {
                                if (colorChoice == "1")
                                {
                                    SendMessage(clientSocket, "Ошибка: число " + num + " не красное");
                                }
                                else
                                {
                                    SendMessage(clientSocket, "Ошибка: число " + num + " не черное");
                                }
                                continue;
                            }
                        }
                        else
                        {
                            SendMessage(clientSocket, "Ошибка: введите число");
                            continue;
                        }
                    }
                    else if (numberChoice != "2")
                    {
                        SendMessage(clientSocket, "Ошибка введите 1 или 2");
                        continue;
                    }
                }

                int winningNumber = random.Next(0, 37);
                string winningColor = GetColor(winningNumber);

                SendMessage(clientSocket, "Выпало: " + winningNumber + " " + winningColor);

                bool colorWin = false;
                bool numberWin = false;

                string chosenColor;
                if (colorChoice == "1")
                {
                    chosenColor = "красное";
                }
                else if (colorChoice == "2")
                {
                    chosenColor = "черное";
                }
                else
                {
                    chosenColor = "зеленое";
                }

                if (chosenColor == winningColor)
                {
                    colorWin = true;
                }

                if (chosenNumber.HasValue)
                {
                    if (chosenNumber.Value == winningNumber)
                    {
                        numberWin = true;
                    }
                }

                if (colorChoice == "3")
                {
                    if (numberWin)
                    {
                        SendMessage(clientSocket, "Угадали");
                    }
                    else
                    {
                        SendMessage(clientSocket, "Не угадали");
                    }
                }
                else if (chosenNumber.HasValue)
                {
                    if (colorWin && numberWin)
                    {
                        SendMessage(clientSocket, "Угадали цвет и число");
                    }
                    else if (colorWin)
                    {
                        SendMessage(clientSocket, "Угадали цвет");
                        SendMessage(clientSocket, "Число не угадано");
                    }
                    else if (numberWin)
                    {
                        SendMessage(clientSocket, "Угадали число");
                        SendMessage(clientSocket, "Цвет не угадан");
                    }
                    else
                    {
                        SendMessage(clientSocket, "Не угадали");
                    }
                }
                else
                {
                    if (colorWin)
                    {
                        SendMessage(clientSocket, "Угадали цвет");
                    }
                    else
                    {
                        SendMessage(clientSocket, "Не угадали цвет");
                    }
                }

                SendMessage(clientSocket, "");
            }
        }
        catch (SocketException ex)
        {
            Console.WriteLine("Сокет клиента ошибка: " + ex.Message);
        }
        catch (Exception ex)
        {
            Console.WriteLine("Ошибка: " + ex.Message);
        }
        finally
        {
            if (clientSocket != null && clientSocket.Connected)
            {
                clientSocket.Shutdown(SocketShutdown.Both);
                clientSocket.Close();
            }
            Console.WriteLine("Клиент отключен");
        }
    }

    static string GetColor(int number)
    {
        if (number == 0) return "зеленое";

        foreach (int red in redNumbers)
            if (red == number) return "красное";

        return "черное"; 
    }

    static void SendMessage(Socket socket, string message)
    {
        try
        {
            byte[] data = Encoding.UTF8.GetBytes(message + "\n");
            socket.Send(data);
        }
        catch (SocketException ex)
        {
            Console.WriteLine("Ошибка отправки: " + ex.Message);
        }
        catch (Exception ex)
        {
            Console.WriteLine("Ошибка при отправке: " + ex.Message);
        }
    }
}