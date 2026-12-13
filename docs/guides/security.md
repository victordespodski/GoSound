# Stage 2 security boundaries

| Boundary | Implemented behavior |
| --- | --- |
| Authentication | Identity verifies passwords and issues a cookie |
| Role access | Studio requires Creator or Admin |
| Content ownership | Studio queries require the current user's owner identifier |
| Public visibility | Both the show and episode must be published |
| Request forgery | Unsafe MVC actions require an antiforgery token |
| Return URL | Login only redirects to a local return URL |
| Audio path | Generated keys are validated before resolving a file path |

The application takes the user identifier from authenticated claims rather than a form field. Hidden buttons are only navigation: server checks remain necessary when a user directly submits a URL or POST.

Public registration can assign Creator or Listener but never Admin. Admin is a prepared role, not a finished moderation interface, and it does not bypass the Studio ownership filter.

Before public hosting, configure HTTPS, protected deployment secrets, backups, persistent storage and suitable resource limits. Demo initialization is restricted to Development and should not be enabled on a public production server. The upload signature check is not antivirus scanning. Email verification and recovery flows remain unfinished.
