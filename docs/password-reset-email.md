# Password reset email

TaskFlow sends reset codes through Brevo SMTP when configured. The Brevo Free plan currently allows up to 300 email sends per day. See [Brevo Free plan limits](https://help.brevo.com/hc/en-us/articles/208580669-FAQs-What-are-the-limits-of-the-Free-plan).

## Brevo setup

1. Create a Brevo account and verify a sender email address or domain.
2. Open **SMTP & API** settings and create an SMTP key.
3. Use smtp-relay.brevo.com on port 587 with STARTTLS. Use the SMTP login shown in Brevo and the SMTP key as the password. See [Brevo SMTP setup](https://help.brevo.com/hc/en-us/articles/7924908994450-Send-transactional-emails-using-Brevo-SMTP).

## Local development

From the repository root in PowerShell, set these variables in the current terminal session and start the API:

    $env:Email__Smtp__Host = "smtp-relay.brevo.com"
    $env:Email__Smtp__Port = "587"
    $env:Email__Smtp__Username = "YOUR_BREVO_SMTP_LOGIN"
    $env:Email__Smtp__Password = "YOUR_BREVO_SMTP_KEY"
    $env:Email__Smtp__FromEmail = "your-verified-sender@example.com"
    $env:Email__Smtp__FromName = "TaskFlow"
    dotnet run --project .\TaskFlow.API\TaskFlow.API.csproj

If SMTP isn't configured in Development, the local fallback remains: the generated OTP appears in a toast. With SMTP configured, the OTP is emailed and is not included in the API response.

## Docker Compose

Copy .env.example to .env, fill in the TASKFLOW_EMAIL_SMTP_* values and TASKFLOW_EMAIL_FROM_EMAIL, then recreate the API:

    docker compose up -d --build api

.env is ignored by Git.

## IIS / production

Set these environment variables for the API application in IIS. Keep the credentials out of source-controlled files:

- Email__Smtp__Host
- Email__Smtp__Port
- Email__Smtp__Username
- Email__Smtp__Password
- Email__Smtp__FromEmail
- Email__Smtp__FromName

Recycle the TaskFlow API application pool after changing them. Production returns a configuration error if SMTP settings are missing rather than silently reporting that an email was sent.
