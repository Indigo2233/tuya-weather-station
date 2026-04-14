using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NINA.Core.Utility;
using NINA.Equipment.Interfaces;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace TuyaWeatherPlugin {

    public class TuyaWeatherDriver : BaseINPC, IWeatherData {

        private readonly string serverAddress;
        private readonly int serverPort;
        private readonly int deviceNumber;
        private static readonly HttpClient httpClient = new HttpClient();
        private CancellationTokenSource updateCts;
        private Task updateTask;
        private int clientTransactionId = 0;
        private const double POLL_INTERVAL_SECONDS = 30;

        public TuyaWeatherDriver(string id, string address, int port, int deviceNumber) {
            Id = id;
            this.serverAddress = address;
            this.serverPort = port;
            this.deviceNumber = deviceNumber;
            Name = $"Tuya Weather @ {address}:{port}";
        }

        public string Id { get; }
        public string Name { get; }
        public string DisplayName => Name;
        public string Category => "Tuya Weather";
        public string Description => "Tuya Weather Station via ASCOM Alpaca";
        public string DriverInfo => $"Tuya Weather Alpaca Client v1.0 -> {serverAddress}:{serverPort}";
        public string DriverVersion => "1.0.0";
        public bool HasSetupDialog => false;
        public IList<string> SupportedActions => new List<string>();

        private bool _connected;
        public bool Connected {
            get => _connected;
            private set { _connected = value; RaisePropertyChanged(); }
        }

        private double _temperature = double.NaN;
        public double Temperature { get => _temperature; private set { _temperature = value; RaisePropertyChanged(); } }

        private double _humidity = double.NaN;
        public double Humidity { get => _humidity; private set { _humidity = value; RaisePropertyChanged(); } }

        private double _dewPoint = double.NaN;
        public double DewPoint { get => _dewPoint; private set { _dewPoint = value; RaisePropertyChanged(); } }

        private double _pressure = double.NaN;
        public double Pressure { get => _pressure; private set { _pressure = value; RaisePropertyChanged(); } }

        private double _windSpeed = double.NaN;
        public double WindSpeed { get => _windSpeed; private set { _windSpeed = value; RaisePropertyChanged(); } }

        private double _windGust = double.NaN;
        public double WindGust { get => _windGust; private set { _windGust = value; RaisePropertyChanged(); } }

        private double _windDirection = double.NaN;
        public double WindDirection { get => _windDirection; private set { _windDirection = value; RaisePropertyChanged(); } }

        private double _rainRate = double.NaN;
        public double RainRate { get => _rainRate; private set { _rainRate = value; RaisePropertyChanged(); } }

        public double CloudCover => double.NaN;
        public double SkyBrightness => double.NaN;
        public double SkyQuality => double.NaN;
        public double SkyTemperature => double.NaN;
        public double StarFWHM => double.NaN;

        private double _averagePeriod = 0;
        public double AveragePeriod { get => _averagePeriod; set => _averagePeriod = value; }

        private string BaseUrl => $"http://{serverAddress}:{serverPort}/api/v1/observingconditions/{deviceNumber}";

        public async Task<bool> Connect(CancellationToken token) {
            try {
                var tid = Interlocked.Increment(ref clientTransactionId);
                var content = new FormUrlEncodedContent(new[] {
                    new KeyValuePair<string, string>("Connected", "true"),
                    new KeyValuePair<string, string>("ClientTransactionID", tid.ToString()),
                });
                var response = await httpClient.PutAsync($"{BaseUrl}/connected", content, token);
                response.EnsureSuccessStatusCode();

                Connected = true;
                await PollWeatherData();

                updateCts?.Dispose();
                updateCts = new CancellationTokenSource();
                updateTask = UpdateWorker(updateCts.Token);

                Logger.Info($"TuyaWeather: Connected to {serverAddress}:{serverPort}");
                return true;
            } catch (Exception ex) {
                Logger.Error($"TuyaWeather: Connect failed - {ex.Message}");
                Connected = false;
                return false;
            }
        }

        public void Disconnect() {
            try {
                updateCts?.Cancel();
                updateCts?.Dispose();
                updateCts = null;

                var tid = Interlocked.Increment(ref clientTransactionId);
                var content = new FormUrlEncodedContent(new[] {
                    new KeyValuePair<string, string>("Connected", "false"),
                    new KeyValuePair<string, string>("ClientTransactionID", tid.ToString()),
                });
                httpClient.PutAsync($"{BaseUrl}/connected", content).Wait(TimeSpan.FromSeconds(3));
            } catch { }

            Connected = false;
            Logger.Info("TuyaWeather: Disconnected");
        }

        private async Task UpdateWorker(CancellationToken ct) {
            while (!ct.IsCancellationRequested) {
                try {
                    await Task.Delay(TimeSpan.FromSeconds(POLL_INTERVAL_SECONDS), ct);
                    await PollWeatherData();
                } catch (OperationCanceledException) {
                    break;
                } catch (Exception ex) {
                    Logger.Debug($"TuyaWeather: Poll error - {ex.Message}");
                }
            }
        }

        private async Task PollWeatherData() {
            Temperature = await GetPropertyDouble("temperature");
            Humidity = await GetPropertyDouble("humidity");
            DewPoint = await GetPropertyDouble("dewpoint");
            Pressure = await GetPropertyDouble("pressure");
            WindSpeed = await GetPropertyDouble("windspeed");
            WindGust = await GetPropertyDouble("windgust");
            WindDirection = await GetPropertyDouble("winddirection");
            RainRate = await GetPropertyDouble("rainrate");
        }

        private async Task<double> GetPropertyDouble(string property) {
            try {
                var tid = Interlocked.Increment(ref clientTransactionId);
                var url = $"{BaseUrl}/{property}?ClientTransactionID={tid}";
                var response = await httpClient.GetStringAsync(url);
                var json = JObject.Parse(response);

                int errorNumber = json.Value<int>("ErrorNumber");
                if (errorNumber != 0) return double.NaN;

                return json.Value<double>("Value");
            } catch {
                return double.NaN;
            }
        }

        public void SetupDialog() { }
        public string Action(string actionName, string actionParameters) => throw new NotImplementedException();
        public string SendCommandString(string command, bool raw = true) => throw new NotImplementedException();
        public bool SendCommandBool(string command, bool raw = true) => throw new NotImplementedException();
        public void SendCommandBlind(string command, bool raw = true) => throw new NotImplementedException();
    }
}
