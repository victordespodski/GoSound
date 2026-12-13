# Accounts and authentication

## Registration
Open **Регистрация**. Enter a display name, email, password and matching confirmation. Passwords require at least eight characters with uppercase and lowercase letters, a digit and a symbol. An email must be unique.

Select **Профил на автор** only if you want to publish. The server assigns Creator or Listener from this choice; the public form cannot grant Admin. In this educational version authors do not need a separate approval step.

## Sign in and sign out
Open **Вход** and use your email and password. Identity manages the password hash and authentication cookie. Five failed login attempts trigger temporary lockout. Use **Изход** to end the session; logout is a POST action with an antiforgery token.

A return address after login must be local. An external return URL is ignored. Error messages do not distinguish a missing email from a wrong password.

## Limits
Email confirmation, password-reset email and external sign-in providers are not implemented. Demo passwords are entered locally and must not be added to repository files. Existing demo accounts keep their original password on later startups.
