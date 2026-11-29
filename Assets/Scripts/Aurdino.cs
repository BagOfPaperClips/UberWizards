using System;
using System.Collections;
using System.IO.Ports;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

public class Aurdino : MonoBehaviour
{
    public string portName = "COM4";
    public int baudRate = 19200;
    public int connectTimeoutMs = 2000; //2 second timeout

    private SerialPort serialPort;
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

    public bool isArduinoConnected = false;

    void Start()
    {
        StartCoroutine(TryConnect());
    }

    IEnumerator TryConnect()
    {
        if (!SerialPort.GetPortNames().Contains(portName))
        {
            Debug.Log("COM not found");
            isArduinoConnected = false;
            yield break;
        }

        serialPort = new SerialPort(portName, baudRate);
        serialPort.ReadTimeout = 50;
        serialPort.WriteTimeout = 50;

        Task openTask = Task.Run(() =>
        {
            try
            {
                serialPort.Open();
            }
            catch (Exception)
            {
            }
        });

        // Wait until either the port opens OR your custom timeout expires
        float timer = 0f;
        float maxWaitSeconds = connectTimeoutMs / 1000f;

        while (!openTask.IsCompleted && timer < maxWaitSeconds)
        {
            timer += Time.deltaTime;
            yield return null;
        }

       
        if (openTask.IsCompleted && serialPort != null && serialPort.IsOpen)
        {
            isArduinoConnected = true;
            Debug.Log("HC-05 Connected!!");
        }
        else
        {
            
            isArduinoConnected = false;

            // Dispose in background if the driver is still hanging
            SerialPort portToClose = serialPort;
            serialPort = null;
            _ = Task.Run(() => 
            { 
                try 
                { portToClose?.Dispose(); } 
                catch 
                { 
                } 
            });
        }
    }

    void Update()
    {
        if (isArduinoConnected && serialPort != null && serialPort.IsOpen && serialPort.BytesToRead > 0)
        {
            try
            {
                latestMessage = serialPort.ReadLine();

                string[] sections = latestMessage.Trim().Split(',');
                if (sections.Length != 7) return;

                roll = float.Parse(sections[0]);
                pitch = float.Parse(sections[1]);
                yaw = float.Parse(sections[2]);
                Xvalues = float.Parse(sections[3]);
                Yvalues = float.Parse(sections[4]);
                button1 = int.Parse(sections[5]);
                button2 = int.Parse(sections[6]);
            }
            catch (TimeoutException)
            {
            }
            catch (Exception e)
            {
                Debug.LogWarning("Serial read error: " + e.Message);
            }

            if (button1 == 1 && button2 == 1)
            {
                Debug.Log("BOTH ARE CLICKED");
                yawSet = yaw;
                xSet = Xvalues;
                ySet = Yvalues;
            }

            NEWXvalues = xSet - Xvalues;
            NEWYvalues = ySet - Yvalues;
            newYaw = yawSet - yaw;

            Debug.Log("NewYaw: " + newYaw);
            Debug.Log("zeroing value: " + yawSet);
            Debug.Log("RAWYaw: " + yaw);
        }
    }

    void OnApplicationQuit()
    {
        if (serialPort != null && serialPort.IsOpen)
        {
            serialPort.Close();
        }
    }
}
