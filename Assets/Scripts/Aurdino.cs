using System;
using System.Collections;
using System.Globalization;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public class Aurdino : MonoBehaviour
{
    public string portName = "COM4";
    public int baudRate = 19200;
    public int connectTimeoutMs = 15000;

    private SerialPort serialPort;
    private Thread readThread;
    private volatile bool keepReading = false;
    private volatile string latestRawLine = null;
    private volatile bool gotFirstValidLine = false;
    private volatile string debugRawSample = null;

    [SerializeField] GameObject readied;

    public string latestMessage;

    public float roll;
    public float pitch;
    public float yaw;
    public float Xvalues;
    public float Yvalues;
    public static int button1;
    public static int button2;

    public float NEWXvalues;
    public float NEWYvalues;

    public static float newYaw;
    public float yawSet;
    public float xSet;
    public float ySet;

    public float newRoll;
    public float rollSet;

    public static float newPitch;
    public float pitchSet;

    public bool isArduinoConnected = false;

    public static bool SpellEngaged1;

    void Start()
    {
        readied.SetActive(false);
        StartCoroutine(TryConnect());
    }

    IEnumerator TryConnect()
    {
        string[] ports = SerialPort.GetPortNames();
        if (!ports.Any(p => p.Equals(portName, StringComparison.OrdinalIgnoreCase)))
        {
            Debug.LogWarning($"[BT] {portName} not listed in Windows ports.");
            yield break;
        }

        string formattedPort = portName.StartsWith(@"\\.\") ? portName : @"\\.\" + portName;

        // Keep configuration minimal—Windows 11 Bluetooth SPP dislikes DTR/RTS/DiscardInBuffer
        serialPort = new SerialPort(formattedPort, baudRate, Parity.None, 8, StopBits.One)
        {
            ReadTimeout = 500,
            WriteTimeout = 500
        };

        Exception openException = null;
        Debug.Log($"[BT] Attempting Open() on {portName}...");

        Task openTask = Task.Run(() =>
        {
            try
            {
                serialPort.Open();
            }
            catch (Exception ex)
            {
                openException = ex;
            }
        });

        float timer = 0f;
        float maxWaitSeconds = connectTimeoutMs / 1000f;

        while (!openTask.IsCompleted && timer < maxWaitSeconds)
        {
            timer += Time.unscaledDeltaTime;
            yield return null;
        }

        if (!openTask.IsCompleted)
        {
            Debug.LogWarning($"[BT] Open() hung past {maxWaitSeconds}s.");
            CleanupPort();
            yield break;
        }

        if (openException != null || serialPort == null || !serialPort.IsOpen)
        {
            Debug.LogWarning($"[BT] Open() failed: {openException?.Message}");
            CleanupPort();
            yield break;
        }

        Debug.Log($"[BT] Port opened in {timer:F1}s! Listening for raw bytes...");

        keepReading = true;
        gotFirstValidLine = false;
        readThread = new Thread(ReadRawBytesLoop) { IsBackground = true };
        readThread.Start();

        // Wait up to 6 seconds for valid data after the slow flash starts
        float dataWait = 0f;
        while (!gotFirstValidLine && dataWait < 6.0f)
        {
            dataWait += Time.unscaledDeltaTime;
            yield return null;
        }

        if (gotFirstValidLine)
        {
            isArduinoConnected = true;
            Debug.Log("[BT] Valid data confirmed! Switching to Arduino.");
            readied.SetActive(true);
        }
        else
        {
            Debug.LogWarning($"[BT] Timed out waiting for valid 7-value line. Raw sample seen: '{debugRawSample ?? "NONE (0 bytes received)"}'");
            CleanupPort();
        }
    }

    // Reads raw bytes directly instead of ReadLine() so missing '\n' or '\r' never blocks it
    private void ReadRawBytesLoop()
    {
        StringBuilder sb = new StringBuilder();
        byte[] buffer = new byte[256];

        while (keepReading && serialPort != null && serialPort.IsOpen)
        {
            try
            {
                int bytesRead = serialPort.BaseStream.Read(buffer, 0, buffer.Length);
                if (bytesRead > 0)
                {
                    string chunk = Encoding.ASCII.GetString(buffer, 0, bytesRead);
                    if (debugRawSample == null) debugRawSample = chunk;

                    sb.Append(chunk);
                    string accumulated = sb.ToString();

                    int newlineIndex;
                    while ((newlineIndex = accumulated.IndexOfAny(new[] { '\n', '\r' })) >= 0)
                    {
                        string line = accumulated.Substring(0, newlineIndex).Trim();
                        accumulated = accumulated.Substring(newlineIndex + 1);

                        if (!string.IsNullOrEmpty(line))
                        {
                            debugRawSample = line;
                            if (line.Split(',').Length == 7)
                            {
                                gotFirstValidLine = true;
                                latestRawLine = line;
                            }
                        }
                    }

                    sb.Clear();
                    sb.Append(accumulated);
                }
            }
            catch (TimeoutException) { }
            catch (Exception e)
            {
                if (keepReading)
                {
                    Debug.LogWarning($"[BT] Stream error: {e.Message}");
                    isArduinoConnected = false;
                }
                break;
            }
        }
    }

    void Update()
    {
        if (!isArduinoConnected || string.IsNullOrEmpty(latestRawLine))
            return;

        latestMessage = latestRawLine;
        latestRawLine = null;

        string[] sections = latestMessage.Split(',');
        if (sections.Length != 7)
            return;

        try
        {
            roll = float.Parse(sections[0], CultureInfo.InvariantCulture);
            pitch = float.Parse(sections[1], CultureInfo.InvariantCulture);
            yaw = float.Parse(sections[2], CultureInfo.InvariantCulture);
            Xvalues = float.Parse(sections[3], CultureInfo.InvariantCulture);
            Yvalues = float.Parse(sections[4], CultureInfo.InvariantCulture);
            button1 = int.Parse(sections[5]);
            button2 = int.Parse(sections[6]);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[BT] Parse error on '{latestMessage}': {e.Message}");
            return;
        }

        if (button1 == 1 && button2 == 1)
        {
            yawSet = yaw;
            xSet = Xvalues;
            ySet = Yvalues;
            rollSet = roll;
            pitchSet = pitch;
        }

        NEWXvalues = xSet - Xvalues;
        NEWYvalues = ySet - Yvalues;
        newYaw = yawSet - yaw;

        Debug.Log("newPitch: " + newPitch);
        newPitch = pitchSet - pitch; // 5  / -6
        if (button2 == 1 && button1 != 1)
        {
            SpellEngaged1 = true;
            bool stage1 = false;
            bool stage2 = false;
            Debug.Log("Roll: " + roll);
            Debug.Log("Pitch: " + pitch);
            Debug.Log("Yaw: " + yaw);
            // pitch -7 to -2
            if (-9 > roll && -5 < roll)
            {
                Debug.Log("phase1");
                stage1 = true;
                
            }
            if(- 4 > roll && 0 < roll)
            {
                stage2 = true;
            }
            /*
            if(stage1 && stage2)
            {
                SpellEngaged1 = true;
            }*/
        }
        
    }

    private void CleanupPort()
    {
        keepReading = false;
        isArduinoConnected = false;

        SerialPort portToClose = serialPort;
        serialPort = null;

        if (portToClose != null)
        {
            Task.Run(() =>
            {
                try
                {
                    if (portToClose.IsOpen)
                        portToClose.Close();
                    portToClose.Dispose();
                }
                catch { }
            });
        }
    }

    void OnDestroy()
    {
        CleanupPort();
    }
}
