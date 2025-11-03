using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System.Text.RegularExpressions;
using System.Web.Http;

namespace httpValidaCpf
{
    public static class FnValidaCpf
    {
        [FunctionName("fnvalidacpf")]
        public static async Task<IActionResult> Run(
            [HttpTrigger(AuthorizationLevel.Function,"post", Route = null)] HttpRequest req,
            ILogger log)
        {
            try
            {
                log.LogInformation("Initializing a CPF validation.");

                string requestBody = await new StreamReader(req.Body).ReadToEndAsync();
                
                // Deserialize the request body
                JsonSerializerSettings settings = new JsonSerializerSettings { Error = (sender, args) => { args.ErrorContext.Handled = true; } };
                dynamic data = JsonConvert.DeserializeObject(requestBody, settings);
                if (data == null)
                {
                    log.LogError("No data received.");
                    return new BadRequestObjectResult("Fill in the field CPF, please.");
                }
                string cpf = data?.cpf;

                if (!ValidaCpf(cpf)) return new BadRequestObjectResult("invalid CPF");
            
                var responseMessage = "Valid CPF and clean name in fraud base.";
            
                return new OkObjectResult(responseMessage);
            }
            catch (Exception e)
            {
                log.LogError(e.Message);
                return new ExceptionResult(e, false);
            }
        }

        private static bool ValidaCpf(string cpf)
        {
            if (string.IsNullOrWhiteSpace(cpf)) return false;

            cpf = cpf.Replace(".", "").Replace("-", "");
            if (cpf.Length != 11) return false;

            // Check for invalid CPF numbers using regex
            if (Regex.IsMatch(cpf, @"^(\d)\1{10}$")) return false;

            // Validate first digit
            int[] multipliers1 = { 10, 9, 8, 7, 6, 5, 4, 3, 2 };
            int sum = 0;
            for (int i = 0; i < 9; i++)
            {
                sum += int.Parse(cpf[i].ToString()) * multipliers1[i];
            }

            int remainder = sum % 11;
            int firstDigit = remainder < 2 ? 0 : 11 - remainder;

            if (int.Parse(cpf[9].ToString()) != firstDigit) return false;

            // Validate second digit
            int[] multipliers2 = { 11, 10, 9, 8, 7, 6, 5, 4, 3, 2 };
            sum = 0;
            for (int i = 0; i < 10; i++)
            {
                sum += int.Parse(cpf[i].ToString()) * multipliers2[i];
            }

            remainder = sum % 11;
            int secondDigit = remainder < 2 ? 0 : 11 - remainder;

            if (int.Parse(cpf[10].ToString()) != secondDigit) return false;

            return true;
        }
    }
}
