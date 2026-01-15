using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using GeoMSpoofer.Models;
using System.Diagnostics;

namespace GeoMSpoofer.Services
{
    public class FirebaseAuthService
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;
        private string _currentToken;
        private readonly string _signInUrl;
        private readonly string _signUpUrl;

        public FirebaseAuthService()
        {
            _httpClient = new HttpClient();
            _apiKey = "AIzaSyCly35HVVoOW0scZuW2zWNjnzw0vK3zJzc"; // Firebase Web API Key
            _signInUrl = $"https://identitytoolkit.googleapis.com/v1/accounts:signInWithPassword?key={_apiKey}";
            _signUpUrl = $"https://identitytoolkit.googleapis.com/v1/accounts:signUp?key={_apiKey}";
        }

        public async Task<User> SignInWithEmailAndPassword(string email, string password)
        {
            try
            {
                var payload = new
                {
                    email,
                    password,
                    returnSecureToken = true
                };

                string jsonPayload = JsonConvert.SerializeObject(payload);
                var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");
                
                var response = await _httpClient.PostAsync(_signInUrl, content);
                var responseContent = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    dynamic result = JsonConvert.DeserializeObject(responseContent);
                    
                    // Save the token
                    _currentToken = result.idToken;
                    
                    var user = new User();
                    user.UserId = result.localId;
                    user.Email = result.email;
                    user.DisplayName = result.displayName ?? email.Split('@')[0];
                    user.Token = _currentToken;
                    
                    return user;
                }
                else
                {
                    // Parse error message
                    dynamic errorResponse = JsonConvert.DeserializeObject(responseContent);
                    string errorMessage = errorResponse?.error?.message ?? "Authentication failed";
                    
                    // Map Firebase error codes to user-friendly messages
                    switch (errorMessage)
                    {
                        case "EMAIL_NOT_FOUND":
                            throw new Exception("Email address not found. Please check your email or register.");
                        case "INVALID_PASSWORD":
                            throw new Exception("Incorrect password. Please try again.");
                        case "USER_DISABLED":
                            throw new Exception("This account has been disabled. Please contact support.");
                        default:
                            throw new Exception($"Authentication error: {errorMessage}");
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Login failed: {ex.Message}", ex);
            }
        }

        public async Task<User> SignUpWithEmailAndPassword(string email, string password)
        {
            try
            {
                var payload = new
                {
                    email,
                    password,
                    returnSecureToken = true
                };

                string jsonPayload = JsonConvert.SerializeObject(payload);
                var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync(_signUpUrl, content);
                var responseContent = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    dynamic result = JsonConvert.DeserializeObject(responseContent);
                    
                    // Save the token
                    _currentToken = result.idToken;
                    
                    var user = new User();
                    user.UserId = result.localId;
                    user.Email = result.email;
                    user.DisplayName = result.displayName ?? email.Split('@')[0];
                    user.Token = _currentToken;
                    
                    return user;
                }
                else
                {
                    // Parse error message
                    dynamic errorResponse = JsonConvert.DeserializeObject(responseContent);
                    string errorMessage = errorResponse?.error?.message ?? "Registration failed";
                    
                    // Map Firebase error codes to user-friendly messages
                    switch (errorMessage)
                    {
                        case "EMAIL_EXISTS":
                            throw new Exception("Email address already in use. Try logging in instead.");
                        case "OPERATION_NOT_ALLOWED":
                            throw new Exception("Password sign-up is disabled for this project.");
                        case "TOO_MANY_ATTEMPTS_TRY_LATER":
                            throw new Exception("Too many unsuccessful attempts. Please try again later.");
                        default:
                            throw new Exception($"Registration error: {errorMessage}");
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Registration failed: {ex.Message}", ex);
            }
        }



        public void SignOut()
        {
            _currentToken = null;
        }

        public string GetCurrentToken()
        {
            return _currentToken;
        }

        public async Task SendPasswordResetEmail(string email)
        {
            try
            {
                var resetUrl = $"https://identitytoolkit.googleapis.com/v1/accounts:sendOobCode?key={_apiKey}";
                
                var payload = new
                {
                    requestType = "PASSWORD_RESET",
                    email
                };

                string jsonPayload = JsonConvert.SerializeObject(payload);
                var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync(resetUrl, content);
                var responseContent = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    dynamic errorResponse = JsonConvert.DeserializeObject(responseContent);
                    string errorMessage = errorResponse?.error?.message ?? "Password reset failed";
                    throw new Exception($"Password reset error: {errorMessage}");
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Password reset failed: {ex.Message}", ex);
            }
        }
    }
}