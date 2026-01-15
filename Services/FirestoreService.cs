using System;
using System.Net.Http;
using System.Threading.Tasks;
using System.Text;
using Newtonsoft.Json;
using GeoMSpoofer.Models;
using System.Collections.Generic;
using System.Windows; // Das hier fehlt für MessageBox




namespace GeoMSpoofer.Services
{
    public class FirestoreService
    {
        private readonly HttpClient _httpClient;
        private readonly string _projectId;
        private readonly string _baseUrl;

        public FirestoreService()
        {
            _httpClient = new HttpClient();
            _projectId = "geom-t"; // Firebase project ID from input
            _baseUrl = $"https://firestore.googleapis.com/v1/projects/{_projectId}/databases/(default)/documents";
        }

        public async Task<License> GetUserLicense(string userId)
        {
            try
            {
                var userEmail = App.CurrentUser.Email;
                var url = $"{_baseUrl}/licenses";
                var response = await _httpClient.GetAsync(url);
                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    var firestoreResponse = JsonConvert.DeserializeObject<FirestoreListResponse>(content);
                    if (firestoreResponse?.Documents != null)
                    {
                        foreach (var doc in firestoreResponse.Documents)
                        {
                            if (doc.Fields.ContainsKey("usedBy") &&
                                doc.Fields["usedBy"].StringValue == userEmail)
                            {
                                // Direkte Datum-Parsing ohne separate Methode:
                                DateTime expiryDate = DateTime.MinValue;
                                if (doc.Fields.ContainsKey("expiryDate"))
                                {
                                    var expiryField = doc.Fields["expiryDate"];
                                    if (expiryField.TimestampValue != null)
                                    {
                                        DateTime.TryParse(expiryField.TimestampValue, out expiryDate);
                                    }
                                    else if (expiryField.StringValue != null)
                                    {
                                        DateTime.TryParse(expiryField.StringValue, out expiryDate);
                                    }
                                }
                                DateTime createdDate = DateTime.MinValue;
                                if (doc.Fields.ContainsKey("createdAt"))
                                {
                                    var createdField = doc.Fields["createdAt"];
                                    if (createdField.TimestampValue != null)
                                    {
                                        DateTime.TryParse(createdField.TimestampValue, out createdDate);
                                    }
                                    else if (createdField.StringValue != null)
                                    {
                                        DateTime.TryParse(createdField.StringValue, out createdDate);
                                    }
                                }
                                // GetDocumentId direkt ersetzen:
                                var parts = doc.Name.Split('/');
                                string licenseId = parts[parts.Length - 1];
                                var license = new License
                                {
                                    LicenseId = licenseId,
                                    UserId = userId,
                                    IsUsed = doc.Fields.ContainsKey("isUsed") ? doc.Fields["isUsed"].BooleanValue : false,
                                    IsValid = doc.Fields.ContainsKey("status") ? doc.Fields["status"].StringValue == "used" : false,
                                    ExpirationDate = expiryDate,
                                    CreatedAt = createdDate,
                                    Status = doc.Fields.ContainsKey("status") ? doc.Fields["status"].StringValue : "",
                                    UsedBy = doc.Fields.ContainsKey("usedBy") ? doc.Fields["usedBy"].StringValue : ""
                                };
                                return license;
                            }
                        }
                    }
                }
                return null;
            }
            catch (Exception ex)
            {
                throw new Exception($"Error getting user license: {ex.Message}");
            }
        }




        private DateTime ParseFirestoreDate(Dictionary<string, FirestoreValue> fields, string fieldName)
        {
            if (fields.ContainsKey(fieldName))
            {
                var field = fields[fieldName];
                if (field.TimestampValue != null)
                {
                    if (DateTime.TryParse(field.TimestampValue, out DateTime parsedDate))
                    {
                        return parsedDate;
                    }
                }
                else if (field.StringValue != null)
                {
                    if (DateTime.TryParse(field.StringValue, out DateTime parsedDate))
                    {
                        return parsedDate;
                    }
                }
            }
            return DateTime.MinValue;
        }
        private string GetDocumentId(string documentPath)
        {
            var parts = documentPath.Split('/');
            return parts[parts.Length - 1];
        }







        public class FirestoreListResponse
        {
            public List<FirestoreDocument> Documents { get; set; } = new List<FirestoreDocument>();
        }
        public class FirestoreDocument
        {
            public string Name { get; set; }
            public Dictionary<string, FirestoreValue> Fields { get; set; } = new Dictionary<string, FirestoreValue>();
        }
        public class FirestoreValue
        {
            public string StringValue { get; set; }
            public bool BooleanValue { get; set; }
            public string TimestampValue { get; set; }
        }




        public async Task<License> VerifyLicense(string userId, string licenseKey)
        {
            try
            {
                // Get the firebase auth token
                string authToken = App.AuthService.GetCurrentToken();
                if (string.IsNullOrEmpty(authToken))
                {
                    throw new Exception("Authentication token is missing. Please login again.");
                }

                // Set auth header
                _httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", authToken);
                
                // Directly query Firestore for the specific document with the license key as ID
                var response = await _httpClient.GetAsync($"{_baseUrl}/licenses/{licenseKey}");
                
                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    var result = JsonConvert.DeserializeObject<dynamic>(content);
                    
                    if (result == null)
                    {
                        return null; // No license found with this key
                    }
                    
                    var licenseData = result.fields;
                    
                    // Check if the license is already used
                    bool isUsed = GetBoolValue(licenseData.isUsed);
                    
                    // If the license is already used, it's invalid
                    if (isUsed)
                    {
                        return null;
                    }
                    
                    var license = new License
                    {
                        LicenseId = licenseKey,
                        UserId = userId, // Assign to current user
                        LicenseKey = licenseKey,
                        CreatedAt = ParseTimestamp(licenseData.createdAt),
                        ExpirationDate = ParseTimestamp(licenseData.expiryDate), // Note the field name from the screenshot
                        IsUsed = false, // Will be marked as used when updated
                        IsValid = true
                    };
                    
                    // Check if license is expired
                    if (license.IsExpired)
                    {
                        return null;
                    }
                    
                    // Update the license in Firestore to mark it as used and assign to this user
                    await UpdateLicense(license);
                    
                    return license;
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    return null; // License key doesn't exist
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    throw new Exception($"Failed to verify license: {errorContent}");
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Error verifying license: {ex.Message}", ex);
            }
        }

        private async Task UpdateLicense(License license)
        {
            try
            {
                // Get the firebase auth token
                string authToken = App.AuthService.GetCurrentToken();
                if (string.IsNullOrEmpty(authToken))
                {
                    throw new Exception("Authentication token is missing. Please login again.");
                }

                // Set auth header
                _httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", authToken);
                
                // Prepare the update data - only update isUsed field based on the Firestore structure
                var updateData = new
                {
                    fields = new
                    {
                        isUsed = new { booleanValue = true }
                    }
                };
                
                var jsonContent = JsonConvert.SerializeObject(updateData);
                var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");
                
                // Use PATCH to update specific fields
                var method = new HttpMethod("PATCH");
                // Use license key as document ID, and only update isUsed field
                var request = new HttpRequestMessage(method, $"{_baseUrl}/licenses/{license.LicenseKey}?updateMask.fieldPaths=isUsed")
                {
                    Content = content
                };
                
                var response = await _httpClient.SendAsync(request);
                
                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    throw new Exception($"Failed to update license: {errorContent}");
                }
                
                // Update local object
                license.IsUsed = true;
            }
            catch (Exception ex)
            {
                throw new Exception($"Error updating license: {ex.Message}", ex);
            }
        }

        #region Helper Methods
        private string GetStringValue(dynamic field)
        {
            if (field == null || field.stringValue == null)
            {
                return string.Empty;
            }
            
            return field.stringValue.ToString();
        }
        
        private bool GetBoolValue(dynamic field)
        {
            if (field == null || field.booleanValue == null)
            {
                return false;
            }
            
            return (bool)field.booleanValue;
        }
        
        private DateTime ParseTimestamp(dynamic field)
        {
            if (field == null || field.timestampValue == null)
            {
                return DateTime.Now;
            }
            
            return DateTime.Parse(field.timestampValue.ToString());
        }
        
        private string GetLastSegment(string path)
        {
            var segments = path.Split('/');
            return segments[segments.Length - 1];
        }
        #endregion
    }
}