using Microsoft.VisualStudio.TestPlatform.CommunicationUtilities;
using NUnit.Framework;
using RestSharp;
using RestSharp.Authenticators;
using Revues.Models;
using System.Net;
using System.Text.Json;


namespace Revues
{
    [TestFixture]
    public class RevueTests
    {

        private RestClient client;
        private static string? lastCreatedRevueId;
        private static string baseURL = "https://d2925tksfvgq8c.cloudfront.net";

        [OneTimeSetUp]
        public void Setup()
        {
            string token = GetJwtToken("heartbeatsf@abv.bg", "82469314");


            var options = new RestClientOptions(baseURL)
            {
                Authenticator = new JwtAuthenticator(token)
            };

            client = new RestClient(options);
        }


        private string GetJwtToken(string email, string password)
        {
            var loginClient = new RestClient(baseURL);

            var request = new RestRequest("/api/User/Authentication", Method.Post);
            request.AddJsonBody(new { email, password });

            var response = loginClient.Execute(request);

            var json = JsonSerializer.Deserialize<JsonElement>(response.Content);
            return json.GetProperty("accessToken").GetString();


        }



        [Test, Order(1)]
        public void CreateRevueWithRequiredFields_ShouldReturnCreated()
        {
            var newRevue = new
            {
                Title = "Crafts Today",
                Url = "",
                Description = "Hands, Spirit, Inspiration"

            };

            var request = new RestRequest("/api/Revue/Create", Method.Post);
            request.AddJsonBody(newRevue);
            var response = client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            var json = JsonSerializer.Deserialize<JsonElement>(response.Content);
            var msg = json.GetProperty("msg").GetString();
            Assert.That(msg, Is.EqualTo("Successfully created!"));


        }

        [Test, Order(2)]
        
        public void GetAllRevues_ShouldReturnListOfRevues()
        {
            var request = new RestRequest("/api/Revue/All", Method.Get);
            var response = client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), response.Content);

            var revues = JsonSerializer.Deserialize<JsonElement[]>(response.Content);
            Assert.That(revues, Is.Not.Null, "Response is not an array.");
            Assert.That(revues!.Length, Is.GreaterThan(0), "No revues returned.");

         
            var item = revues[0]; 

           
            lastCreatedRevueId = GetStringPropCI(item, "revueId", "id", "storyId");
            Assert.That(lastCreatedRevueId, Is.Not.Null.And.Not.Empty,
                "Could not capture revue id. Object: " + item.GetRawText());
        }

        private static string? GetStringPropCI(JsonElement obj, params string[] names)
        {
            foreach (var p in obj.EnumerateObject())
            {
                foreach (var n in names)
                {
                    if (string.Equals(p.Name, n, StringComparison.OrdinalIgnoreCase) &&
                        p.Value.ValueKind == JsonValueKind.String)
                    {
                        return p.Value.GetString();
                    }
                }
            }
            return null;
        }


        [Test, Order(3)]
        

        public void EditExistingRevue_ShouldReturnSuccess()
        {
           

            var editRequest = new 
            { 
                Title = "Edited...", 
                Url = "", 
                Description = "Updated test idea description."
            };



            var request = new RestRequest("/api/Revue/Edit", Method.Put)
                .AddQueryParameter("revueId", lastCreatedRevueId)
                .AddJsonBody(editRequest);

            var response = client.Execute(request);
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), response.Content);

            var editResponse = JsonSerializer.Deserialize<JsonElement>(response.Content);
            var msg = editResponse.GetProperty("msg").GetString();
            Assert.That(msg, Is.EqualTo("Edited successfully"));
        }

        [Test, Order(4)]
       
        public void DeleteRevue_ShouldReturnSuccess()
        {
            var request = new RestRequest($"/api/Revue/Delete", Method.Delete);
            request.AddQueryParameter("revueId", lastCreatedRevueId);
            var response = this.client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.Content, Does.Contain("The revue is deleted!"));
        }

        [Test, Order(5)]
        

        public void CreateRevue_WithoutRequiredFields_ShouldReturnBadRequest()
        {
            var revueRequest = new RevueDTO
            {
                Title = "",
                Description = ""
            };

            var request = new RestRequest("/api/Revue/Create", Method.Post);
            request.AddJsonBody(revueRequest);
            var response = this.client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        }

        [Test, Order(6)]
       

        public void EditNonExistingRevue_ShouldReturnBadRequest()
        {
            string fakeRevueId = "123";
            var editRequest = new RevueDTO
            {
                Title = "Edited Non-Existing Idea",
                Url = "",
                Description = "This is an updated test idea description for a non-existing idea."
               
            };
            var request = new RestRequest($"/api/Revue/Edit", Method.Put);
            request.AddQueryParameter("revueId", fakeRevueId);
            request.AddJsonBody(editRequest);
            var response = client.Execute(request);
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(response.Content, Does.Contain("There is no such revue!"));
        }

        [Test, Order(7)]
       
        public void DeleteNonExistingRevue_ShouldReturnBadRequest()
        {
            string fakeRevueId = "123";
            var request = new RestRequest($"/api/Revue/Delete", Method.Delete);
            request.AddQueryParameter("revueId", fakeRevueId);
            var response = this.client.Execute(request);
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(response.Content, Does.Contain("There is no such revue!"));
        }




        [OneTimeTearDown]
        public void Cleanup()
        {
            client?.Dispose();
        }
    }
}