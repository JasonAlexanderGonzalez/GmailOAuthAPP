using Google.Apis.Auth.OAuth2;
using Google.Apis.Gmail.v1;
using Google.Apis.Gmail.v1.Data;
using Google.Apis.Services;
using MimeKit;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

class Program
{
    static async Task Main(string[] args)
    {
        var userToImpersonate = " "; //email impersonate gmail
        var jsonPath = " "; //credentials.json 

        var credential = LoadCredentials(jsonPath, userToImpersonate);
        var gmailService = CreateGmailService(credential);

        await SendEmail(gmailService, userToImpersonate, "email@example.com",
            "Prueba de Gmail API con impersonación",
            "¡Hola! Este es un correo enviado desde Gmail API usando una Service Account.");

        await ListUnreadEmails(gmailService, userToImpersonate);
    }

    static GoogleCredential LoadCredentials(string jsonPath, string userEmail)
    {
        return GoogleCredential.FromFile(jsonPath)
            .CreateScoped(GmailService.Scope.GmailSend, GmailService.Scope.GmailReadonly)
            .CreateWithUser(userEmail);
    }

    static GmailService CreateGmailService(GoogleCredential credential)
    {
        return new GmailService(new BaseClientService.Initializer()
        {
            HttpClientInitializer = credential,
            ApplicationName = "Gmail API Sender",
        });
    }

    static async Task SendEmail(GmailService service, string fromEmail, string toEmail, string subject, string body)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress("Jason Dev", fromEmail));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = subject;
        message.Body = new TextPart("plain") { Text = body };

        using var memoryStream = new MemoryStream();
        await message.WriteToAsync(memoryStream);

        var rawMessage = Convert.ToBase64String(memoryStream.ToArray())
            .Replace("+", "-").Replace("/", "_").Replace("=", "");

        var gmailMessage = new Message { Raw = rawMessage };

        try
        {
            var result = await service.Users.Messages.Send(gmailMessage, "me").ExecuteAsync();
            Console.WriteLine("Mensaje enviado correctamente. ID: " + result.Id);
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error al enviar mensaje: " + ex.Message);
        }
    }

    static async Task ListUnreadEmails(GmailService service, string userId)
    {
        try
        {
            var request = service.Users.Messages.List(userId);
            request.LabelIds = "UNREAD";
            request.IncludeSpamTrash = false;

            var response = await request.ExecuteAsync();

            if (response.Messages == null || response.Messages.Count == 0)
            {
                Console.WriteLine("No hay correos no leídos.");
                return;
            }

            Console.WriteLine($"\nTienes {response.Messages.Count} correos no leídos:\n");

            foreach (var msg in response.Messages)
            {
                var fullMsg = await service.Users.Messages.Get(userId, msg.Id).ExecuteAsync();
                var subject = fullMsg.Payload.Headers.FirstOrDefault(h => h.Name == "Subject")?.Value ?? "(Sin asunto)";
                var from = fullMsg.Payload.Headers.FirstOrDefault(h => h.Name == "From")?.Value ?? "(Remitente desconocido)";
                Console.WriteLine($"📧 De: {from}");
                Console.WriteLine($"📌 Asunto: {subject}");
                Console.WriteLine($"📄 Fragmento: {fullMsg.Snippet}");
                Console.WriteLine(new string('-', 50));
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error al listar correos: " + ex.Message);
        }
    }
}
