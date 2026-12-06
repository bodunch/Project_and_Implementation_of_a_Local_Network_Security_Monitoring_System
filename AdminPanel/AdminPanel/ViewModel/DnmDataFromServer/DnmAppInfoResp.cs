using AdminPanel.Model;
using AdminPanel.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace AdminPanel.ViewModel.DnmDataFromServer
{
    public class DnmAppInfoResp
    {
        private readonly RichTextBox _richTextBox;

        //новий
        private readonly HttpClient _httpClient;
        //всьо

        private string currentTimeStamp;

        //метод - нові вхідні
        public DnmAppInfoResp(RichTextBox richTextBox, HttpClient httpClient)
        {
            _richTextBox = richTextBox;

            //новий
            _httpClient = httpClient;
            //всьо
        }

        public async Task TakeData(string Id, CancellationToken token)
        {
            //старий
            //using HttpClient client = new HttpClient();

            var jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            while (!token.IsCancellationRequested)
            {
                try
                {
                    //старий
                    //string url = "http://localhost:5000/api/clients/dynamicinfo/appinfo";

                    //новий
                    using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, "api/clients/dynamicinfo/appinfo");
                    //всьо

                    //старий
                    //using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, url);

                    request.Headers.Add("ClientId", Id);

                    //новий
                    using HttpResponseMessage response = await _httpClient.SendAsync(request, token);
                    //всьо

                    //старий
                    //HttpResponseMessage response = await client.SendAsync(request, token);

                    if (response.IsSuccessStatusCode)
                    {
                        //старий
                        //var dnmAppInfo = await response.Content.ReadFromJsonAsync<DynamicDataFromServer>();

                        //новий
                        var dnmAppInfo = await response.Content.ReadFromJsonAsync<DynamicDataFromServer>(cancellationToken: token);
                        //всьо

                        if (dnmAppInfo != null)
                        {
                            var appData = JsonSerializer.Deserialize<DnmAppInfo>(dnmAppInfo.JsonPayload, jsonOptions);

                            if (appData != null && dnmAppInfo.TimeStamp != currentTimeStamp)
                            {
                                if (appData.Application != null)
                                {
                                    foreach (var app in appData.Application)
                                    {
                                        string logText = $"App name: {app.AppName} | " +
                                            $"Window title: {app.WindowTitle} " +
                                            $"| Id: {app.Id} " +
                                            $"| RAM: {app.RAM}";

                                        string color = DetermineCurrTextColor.AppDataColor(app);

                                        switch (color)
                                        {
                                            case "red":
                                                RichTextBoxHelper.AppendRedText(_richTextBox, logText);
                                                break;

                                            case "yellow":
                                                RichTextBoxHelper.AppendYellowText(_richTextBox, logText);
                                                break;

                                            case "black":
                                                RichTextBoxHelper.AppendBlackText(_richTextBox, logText);
                                                break;

                                            default:
                                                RichTextBoxHelper.AppendBlackText(_richTextBox, logText);
                                                break;
                                        }
                                    }
                                }

                                currentTimeStamp = dnmAppInfo.TimeStamp;
                            }
                        }
                        else
                        {
                            RichTextBoxHelper.AppendRedText(_richTextBox, "Data not found");
                        }
                    }
                    else
                    {
                        RichTextBoxHelper.AppendRedText(_richTextBox, $"HTTP Error: {(int)response.StatusCode}");
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    RichTextBoxHelper.AppendRedText(_richTextBox, $"ERROR: {ex.Message}");
                }

                try
                {
                    await Task.Delay(5000, token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }
}
