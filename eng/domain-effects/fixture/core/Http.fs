module EffectQualification.Http

open System
open System.Net.Http

let send (client: HttpClient) (request: HttpRequestMessage) = client.SendAsync request
let fetch (client: HttpClient) (uri: Uri) = client.GetStringAsync uri
let post (client: HttpClient) (uri: Uri) (content: HttpContent) = client.PostAsync(uri, content)
let invoke (invoker: HttpMessageInvoker) (request: HttpRequestMessage) =
    invoker.SendAsync(request, Threading.CancellationToken.None)

let makeRequest (uri: Uri) = new HttpRequestMessage(HttpMethod.Get, uri)
let timeout (client: HttpClient) = client.Timeout
let withHeader (request: HttpRequestMessage) = request.Headers.TryAddWithoutValidation("X-Fixture", "yes")
let status (response: HttpResponseMessage) = response.IsSuccessStatusCode
