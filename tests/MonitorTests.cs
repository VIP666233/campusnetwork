using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using CampusNet;
class MonitorTests {
 static int count;
 static void Check(bool ok,string text) { if(!ok)throw new Exception(text); count++; Console.WriteLine("PASS "+text); }
 sealed class Handler:HttpMessageHandler {
  internal int Calls; internal Func<HttpRequestMessage,HttpResponseMessage> Reply;
  protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken ct){Calls++;ct.ThrowIfCancellationRequested();return Task.FromResult(Reply(req));}
 }
 static HttpResponseMessage Response(int status,string location=null) {var r=new HttpResponseMessage((HttpStatusCode)status);if(location!=null)r.Headers.Location=new Uri(location,UriKind.RelativeOrAbsolute);return r;}
 static async Task Run(){
  var ct=CancellationToken.None;
  var h=new Handler{Reply=r=>Response(200)};Check(await NetworkProbe.IsOnlineAsync("https://example.org",ct,h),"200 online");
  h=new Handler{Reply=r=>Response(503)};Check(!await NetworkProbe.IsOnlineAsync("https://example.org",ct,h),"server failure offline");
  h=new Handler{Reply=r=>Response(302,"http://10.0.0.1/login")};Check(!await NetworkProbe.IsOnlineAsync("https://example.org",ct,h) && h.Calls==1,"portal redirect rejected");
  h=new Handler{Reply=r=>Response(302,"http://example.org/login")};Check(!await NetworkProbe.IsOnlineAsync("https://example.org",ct,h),"HTTPS downgrade rejected");
  h=new Handler{Reply=r=>Response(302,"https://example.org:8080/login")};Check(!await NetworkProbe.IsOnlineAsync("https://example.org",ct,h),"port change rejected");
  h=new Handler{Reply=r=>r.RequestUri.AbsolutePath=="/"?Response(302,"/home"):Response(200)};Check(await NetworkProbe.IsOnlineAsync("https://example.org",ct,h) && h.Calls==2,"same host redirect accepted");
  h=new Handler{Reply=r=>Response(302,"/loop")};Check(!await NetworkProbe.IsOnlineAsync("https://example.org",ct,h) && h.Calls==6,"redirect loop bounded");
  var cancel=new CancellationTokenSource();cancel.Cancel();bool cancelled=false;try{await NetworkProbe.IsOnlineAsync("https://example.org",cancel.Token,new Handler{Reply=r=>Response(200)});}catch(OperationCanceledException){cancelled=true;}Check(cancelled,"manual cancellation propagated");
  int calls=0,waits=0;Check(!await NetworkProbe.ConfirmOfflineAsync(()=>{calls++;return Task.FromResult(true);},()=>{waits++;return Task.FromResult(0);}) && calls==1 && waits==0,"healthy network no retry");
  calls=0;Check(!await NetworkProbe.ConfirmOfflineAsync(()=>Task.FromResult(++calls==2),()=>Task.FromResult(0)) && calls==2,"transient failure never reconnects");
  calls=0;Check(await NetworkProbe.ConfirmOfflineAsync(()=>{calls++;return Task.FromResult(false);},()=>Task.FromResult(0)) && calls==2,"two failures reconnect");
  bool interrupted=false;calls=0;try{await NetworkProbe.ConfirmOfflineAsync(()=>{calls++;return Task.FromResult(false);},()=>{throw new OperationCanceledException();});}catch(OperationCanceledException){interrupted=true;}Check(interrupted && calls==1,"cancel stops confirmation");
  var serializer=new JavaScriptSerializer();var old=serializer.Deserialize<Settings>("{}");Check(!old.NetworkMonitorEnabled && old.NetworkMonitorMinutes==5,"old settings default disabled five minutes");
  var saved=serializer.Deserialize<Settings>(serializer.Serialize(new Settings{NetworkMonitorEnabled=true,NetworkMonitorMinutes=12}));Check(saved.NetworkMonitorEnabled && saved.NetworkMonitorMinutes==12,"monitor settings roundtrip");
  Console.WriteLine("ALL "+count+" MONITOR CHECKS PASSED");
 }
 static int Main(){try{Run().GetAwaiter().GetResult();return 0;}catch(Exception e){Console.WriteLine(e);return 1;}}
}