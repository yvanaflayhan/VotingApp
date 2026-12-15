using System.Net;

namespace Voting_app.Services
{
    // The look of the emails. One shared frame, so every email has the same style.
    public static class EmailTemplates
    {
        public static string ResetCode(string userName, string code, int minutes) =>
            Frame(
                "Reset your password",
                $@"<p style='margin:0 0 14px'>Hello <strong>{WebUtility.HtmlEncode(userName)}</strong>,</p>
                   <p style='margin:0 0 22px'>We received a request to reset your password.
                      Enter this code in the app to continue:</p>
                   <div style='text-align:center;margin:0 0 22px'>
                     <span style='display:inline-block;background:#eef2ff;color:#4f46e5;font-size:34px;
                                  font-weight:700;letter-spacing:10px;padding:14px 22px;border-radius:14px'>{code}</span>
                   </div>
                   <p style='margin:0 0 6px;color:#6b7280;font-size:14px'>This code is valid for {minutes} minutes and works only once.</p>
                   <p style='margin:0;color:#6b7280;font-size:14px'>If you did not ask for it, you can ignore this email. Your password stays the same.</p>"
            );

        public static string NoAccount() =>
            Frame(
                "No account found",
                @"<p style='margin:0 0 14px'>Someone asked to reset the password for this email, but there is no VotingApp account with it.</p>
                  <p style='margin:0;color:#6b7280;font-size:14px'>If it was you, try another email or register a new account. If not, ignore this message.</p>"
            );

        public static string PasswordChanged(string userName) =>
            Frame(
                "Your password was changed",
                $@"<p style='margin:0 0 14px'>Hello <strong>{WebUtility.HtmlEncode(userName)}</strong>,</p>
                   <p style='margin:0 0 14px'>Your VotingApp password was just changed.</p>
                   <p style='margin:0;color:#6b7280;font-size:14px'>If it was not you, reset your password again and contact an admin.</p>"
            );

        private static string Frame(string title, string body) =>
            $@"<div style='background:#f4f6fb;padding:32px 12px;font-family:Segoe UI,Arial,sans-serif;color:#1f2937'>
                 <table role='presentation' align='center' width='100%' style='max-width:480px;background:#ffffff;border-radius:20px;overflow:hidden'>
                   <tr><td style='background:#4f46e5;padding:22px 28px;color:#ffffff;font-size:22px;font-weight:700'>
                       Voting<span style='color:#c7d2fe'>App</span></td></tr>
                   <tr><td style='padding:28px'>
                       <h2 style='margin:0 0 18px;font-size:20px'>{title}</h2>
                       {body}
                   </td></tr>
                   <tr><td style='padding:16px 28px;background:#f8f9fc;color:#9ca3af;font-size:12px;text-align:center'>
                       This is an automatic message from VotingApp. Please do not reply.</td></tr>
                 </table>
               </div>";
    }
}
