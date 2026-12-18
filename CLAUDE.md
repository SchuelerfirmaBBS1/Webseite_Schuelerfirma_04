# CLAUDE.md

Leitfaden für Claude-Agents, die in diesem Repository arbeiten.

## Projekt

Webseite der Schülerfirma der BBS1 Lüneburg. Öffentliche Seite plus Admin-Bereich. Geplante Funktionen im Backend (siehe `README.md`):

- Admin-Bereich mit Login
- Termine anlegen/ändern
- Eingegangene Kontaktformulare einsehen
- E-Mail-Adresse ändern, an die Kontaktformulare weitergeleitet werden

Das Datenmodell ist in den Mermaid-Diagrammen `documentation/UMLClassDiagram.mmd` (Klassendiagramm) und `documentation/UMLEntityRelationshipDiagramm.mmd` (ER-Diagramm) beschrieben. Vor Änderungen an Entities dort nachsehen und bei Modelländerungen beide Diagramme mit aktualisieren. Was für die Datenbank-Anbindung (EF Core/MySQL) gilt, steht in `documentation/Datenbank-Implementierung.md`.

## Tech-Stack und Struktur

| Bereich   | Technik                                                                   | Ordner           |
| --------- | ------------------------------------------------------------------------- | ---------------- |
| Frontend  | Vue 3 (`<script setup lang="ts">`), TypeScript, Vite, Tailwind CSS 4, Pinia, Vue Router | `frontend/`      |
| Backend   | C# / ASP.NET Core (Web API), Entity Framework Core                        | `backend/`       |
| Datenbank | MySQL 8.4 (über EF Core, Provider `Pomelo.EntityFrameworkCore.MySql`)    | –                |
| Doku      | Mermaid-Diagramme (`.mmd`)                                                | `documentation/` |
| Deployment | Docker Compose: Caddy (Proxy + Vue-Build), API, `migrate` (EF-Migration-Bundle), MySQL | `deploy/`, `backend/Dockerfile`, `frontend/Dockerfile`, `scripts/` |

Das Backend liegt unter `backend/` (.NET 10, Solution `Schuelerfirma.slnx`):

- `backend/src/Schuelerfirma.Api/` – Web-API mit Controllern. Ordner: `Domain/` (Entities), `Application/` (Services, Interfaces), `Infrastructure/` (technische Umsetzung, z. B. `Http/` für Security-Header und Proxy-Handling), `Controllers/`, `Contracts/` (Request-/Response-DTOs).
- `backend/tests/Schuelerfirma.Api.Tests/` – xUnit; Integrationstests laufen über `WebApplicationFactory<Program>` (`Integration/`).

## Befehle

### Frontend (`cd frontend`)

Node-Version: siehe `frontend/.nvmrc` (24).

```bash
npm install          # Abhängigkeiten installieren
npm run dev          # Dev-Server (Vite)
npm run build        # Type-Check (vue-tsc) + Production-Build
npm run type-check   # nur Type-Check
npm test             # Unit-Tests (Vitest, einmaliger Lauf)
npm run test:watch   # Vitest im Watch-Modus
npm run lint         # oxlint + eslint (mit --fix)
npm run format       # prettier auf src/
```

Tests liegen in `__tests__/`-Ordnern neben dem getesteten Code (`*.spec.ts`), z. B. `src/stores/__tests__/counter.spec.ts`. Vitest läuft mit `jsdom`, Komponenten werden mit `@vue/test-utils` gemountet.

### Backend (`cd backend`)

```bash
dotnet build
dotnet test
dotnet run --project src/Schuelerfirma.Api
dotnet ef migrations add <Name> --project src/Schuelerfirma.Api --output-dir Infrastructure/Persistence/Migrations
dotnet ef database update --project src/Schuelerfirma.Api
```

`dotnet ef` liest den Connection-String aus `ConnectionStrings:Default` (user-secrets/Umgebungsvariable); `migrations add` braucht keine Datenbank. Lokale MySQL über `compose.yaml` im Repo-Root. Die MySQL-Contract-Tests und die SMTP-Tests (`SmtpEmailSenderTests`, Mailpit) starten eigene Container (Testcontainers) und brauchen Docker oder Podman (Podman-Einrichtung im README unter „Tests“).

## Konventionen

### Frontend

- Komponenten als Single-File-Components mit `<script setup lang="ts">`, Composition API.
- Styling mit Tailwind-Utility-Klassen; eigenes CSS nur, wenn Tailwind nicht reicht. Tailwind 4 wird über `@import "tailwindcss";` in `src/assets/main.css` und das Vite-Plugin eingebunden (keine `tailwind.config.js`).
- Import-Alias `@` → `frontend/src`.
- Globaler Zustand in Pinia-Stores (`src/stores/`), Routen in `src/router/index.ts`.
- Prettier (`npm run format`) ist optional und wird in der CI nicht geprüft. Keine reinen Formatierungsänderungen an Dateien vornehmen, die man sonst nicht anfasst. Vor dem Commit `npm run lint`, `npm test` und `npm run build` ausführen.

### Backend

- ASP.NET Core Web API mit Controllern (keine Minimal APIs).
- Frontend und API laufen unter derselben Domain (Reverse Proxy); deshalb gibt es kein CORS.
- Datenzugriff nur über die Repository-Interfaces in `Application/Abstractions/` (nie direkt über einen `DbContext` in Services/Controllern). Ist `ConnectionStrings:Default` gesetzt, laufen die EF-Core-Repositories aus `Infrastructure/Persistence/` (Scoped, arbeiten über `IDbContextFactory`); sonst in Development die In-Memory-Repositories aus `Infrastructure/InMemory/`, und außerhalb von Development startet die App nicht (`PersistenceStartupCheck`). Neue Repositories bekommen abstrakte Contract-Tests in `tests/.../Persistence/`, die für In-Memory und MySQL abgeleitet werden; ein neues Interface kommt in `PersistenceStartupCheck`. Mapping nur per Fluent API in `Infrastructure/Persistence/Configurations/`, Domain-Klassen ohne EF-Attribute. Integrationstests (`ApiFactory`) laufen immer gegen In-Memory. Ein Fremdschlüssel, der ins Leere zeigt, wird als `ReferencedEntityNotFoundException` gemeldet; Services fangen nie `InvalidOperationException` ab (die wirft EF Core auch bei Bugs). In-Memory-Repositories sortieren Namen mit `InMemoryStore.NameOrder`, damit die Reihenfolge der MySQL-Kollation entspricht.
- Passwörter nur über `IPasswordHasher<User>` hashen (210.000 PBKDF2-Iterationen, siehe `PasswordSecurityExtensions`) und neue Passwörter immer mit `PasswordPolicy` prüfen; temporäre Passwörter kommen aus `ITemporaryPasswordGenerator`. Die Richtlinie ist rein statisch (keine externen Dienste); die Liste häufiger Passwörter liegt in `Resources/common-passwords.txt` (Quelle: `Resources/common-passwords.README.md`). Mindestlänge über `Auth:Password:MinLength` (12–128). Groß-/Kleinbuchstabe, Ziffer und Sonderzeichen sind Pflicht (`Auth:Password:Require…`, Standard `true`; Sonderzeichen = weder Buchstabe noch Ziffer noch Leerzeichen); generierte temporäre Passwörter enthalten jede Klasse garantiert. Testpasswörter in Tests müssen die Regeln erfüllen, außer ein Test prüft gezielt eine Verletzung.
- Login: serverseitige Sessions (`SessionTicketStore` auf Basis von `IUserSessionRepository`), Cookie `__Host-sf.session` (HttpOnly, Secure, SameSite=Strict). Die Fallback-Policy verlangt für jeden Endpunkt eine Anmeldung; öffentliche Endpunkte werden ausdrücklich mit `[AllowAnonymous]` markiert. Login-Fehler sind immer identisch (`401`), nie zwischen unbekanntem Benutzer, falschem Passwort, Sperre oder Deaktivierung unterscheiden. Eigene Optionsklassen nicht wie Typen aus `Microsoft.AspNetCore.*` benennen (`SessionOptions`, `LockoutOptions` und `PasswordOptions` kollidieren), daher `Login…Options`/`PasswordPolicyOptions`.
- CSRF: Ein globaler Filter (`CsrfValidationFilter`) prüft bei jedem POST/PUT/PATCH/DELETE das Token aus dem Header `X-XSRF-TOKEN`, auch bei anonymen Endpunkten. Nicht abschalten; `[IgnoreAntiforgeryToken]` nur mit Begründung. Ändert sich die Identität im Request (Login, Logout), neues Token mit `IAntiforgery.IssueCsrfToken(HttpContext, neuerPrincipal)` ausstellen.
- Rate Limiting: Öffentliche schreibende Endpunkte (z. B. Kontaktformular) und alles, was Passwörter prüft, bekommen `[EnableRateLimiting(...)]` mit einer Policy aus `RateLimitPolicies` (`auth`, `contact`). Gezählt wird pro Client-IP (IPv6 pro /64); neue Policies in `RateLimitingExtensions` mit Standardwerten und Konfigurationsabschnitt anlegen.
- Konfiguration: `Auth:*` (Passwort, Sperre, Session), `RateLimiting:*` (Limits), `Authorization:RolePermissions` (Rollenrechte), `Bootstrap:*` (erster Admin, nur über user-secrets/Umgebungsvariablen), `DataProtection:KeysPath` und `ConnectionStrings:Default` (beide Pflicht außerhalb von Development). Details im README.
- Zeitpunkte sind UTC (`DateTime`); Repositories lesen keine Uhr, der Aufrufer übergibt die Zeit. **Ausnahme Termine:** `Event` speichert Berliner Ortszeit als `DateOnly`/`TimeOnly?` (ohne Startzeit = ganztägig), passend zum Frontend-Typ. „Jetzt“ dafür nur über `BerlinTime.Now(TimeProvider)` (einmal in C# umgerechnet, auf Minuten gekürzt); SQL vergleicht Ortszeit mit Ortszeit, kein `CONVERT_TZ`, keine Hilfsspalte. JSON-Uhrzeiten als `"HH:mm"` (`HourMinuteJsonConverter`).
- Fehlerantworten sind ProblemDetails ohne Stacktraces. Zeitabhängige Logik nutzt den injizierten `TimeProvider`, nicht `DateTime.UtcNow`.
- EF Core mit MySQL; Schemaänderungen ausschließlich über Migrations, nie manuell an der Datenbank. Die App wendet Migrations nicht selbst an (`dotnet ef database update` vor dem Start).
- Connection-Strings und Secrets (DB-Passwort, SMTP-Zugangsdaten) nie committen – lokal über `dotnet user-secrets` bzw. Umgebungsvariablen, in `appsettings.json` nur Platzhalter.
- XML-Doc-Comments für öffentliche Klassen und Methoden.
- API-Bereiche: Öffentliche Endpunkte erben von `PublicApiController` (`/api/public/...`, anonym), Verwaltungsendpunkte von `AdminApiController` (`/api/admin/...`, nicht cachebar). Jeder Verwaltungsendpunkt bekommt `[HasPermission(Permissions.…)]`, nie `[AllowAnonymous]`; öffentliche schreibende Endpunkte brauchen `[EnableRateLimiting]`. Andere Pfade außer `/api/auth` gibt es nicht. `ApiAreaRulesTests` prüft das für alle Endpunkte.
- API-Testoberfläche (#51): OpenAPI (`/openapi/v1.json`) und Swagger UI (`/swagger`) nur in Development, eingebunden über `Infrastructure/OpenApi/`. Die einzige Ausnahme von den API-Bereichen ist der OpenAPI-Endpunkt; er liegt unter `/openapi` und trägt die Markierung `DevelopmentToolEndpoint`. Swagger UI steht vor `UseAuthentication`, weil die Fallback-Policy sonst auch die statischen Dateien schützt. Neue Endpunkte dokumentieren ihre eigenen Antworten mit `<response code>` und `[ProducesResponseType]` (Fehler als `ProblemDetails`/`ValidationProblemDetails`); 401, 403, 429 und die CSRF-400 ergänzt `ApiAreaOperationTransformer` aus den Endpunkt-Metadaten.
- Öffentliche Endpunkte bekommen eigene Response-DTOs, nie dieselben wie der Verwaltungsbereich – so wird ein internes Feld nicht versehentlich öffentlich.
- Berechtigungen: Namen stehen im Katalog `Application/Auth/Permissions.cs`, die Zuordnung zu Rollen in `appsettings.json` unter `Authorization:RolePermissions` (nie im Code). Eine neue Berechtigung in beiden eintragen. Mehrere `[HasPermission]` an einem Endpunkt müssen alle erfüllt sein. Solange `User.MustChangePassword` gesetzt ist (Claim `sf:must_change_password`), gewährt `[HasPermission]` nichts; deshalb nie Funktionen für angemeldete Benutzer ohne `[HasPermission]` bauen, außer den Endpunkten unter `/api/auth`.
- Passwortwechsel beendet alle Sessions des Benutzers inklusive der aktuellen; der Benutzer meldet sich neu an. Grund: Der Cookie-Handler kann innerhalb eines angemeldeten Requests keinen neuen Session-Schlüssel ausstellen (er erneuert bei `SignInAsync` den alten).
- Benutzerverwaltung: Fachlogik und Schutzregeln liegen in `UserAdministrationService` (`Application/Users/`), der Controller übersetzt nur in HTTP. Benutzer nie löschen, nur deaktivieren; jede Admin-Aktion mit handelndem Benutzer loggen, temporäre Passwörter nie. Wer `users.manage` hat, ergibt sich aus der Konfiguration, nie aus dem Rollennamen.
- Kontaktformular (#15): Eingaben prüft `ContactRequestService.SubmitAsync` nach dem Trimmen (Meldungen am Feld, alle auf einmal), das Honeypot-Feld `website` führt zu `202` ohne Speichern. Die API hat keinen `JsonStringEnumConverter`: Enums aus Requests (Body und Query) als `string?` annehmen und mit `ExactEnum.TryParse` exakt parsen (Meldung: `ExactEnum.AllowedMessage`), sonst gehen Zahlen und andere Schreibweisen durch und Zahlen landen als undefinierte Werte in der Datenbank.
- E-Mail (#16): Mails gehen nie direkt aus einem Request raus, sondern nur über die Outbox (`ContactRequestEmails`, `ContactRequestEmailDispatcher`); `IEmailSender` ruft nur der Dispatcher auf. Absender ist immer `Smtp:From`, Besucheradressen stehen nur als `Reply-To`, Inhalt nur als reiner Text, Kopfzeilen ohne Zeilenumbrüche (`EmailMessage.HasSafeHeaders`). Nie eine Mail an eine Adresse aus einem Formular schicken (keine Bestätigungsmails). Personendaten von Besuchern liegen nur in `ContactRequests`: Die Outbox speichert keine Kopie, der Mailtext entsteht erst beim Versand, Empfänger ist die dann gültige `ApplicationSettings.ContactEmail`. Gescheiterte Mails bleiben `Failed`, bis ein Admin sie neu startet; nur die, die auf eine Kontaktadresse gewartet haben (`ContactRequestEmailService.NoContactEmailError`), reiht das Speichern der Adresse automatisch neu ein. Der Dispatcher liest die Kontaktadresse vor jeder Mail neu und prüft nach dem Markieren als `NoContactEmailError` noch einmal, ob inzwischen eine gespeichert wurde (sonst bliebe eine Mail hängen, die gleichzeitig mit dem Speichern scheitert). Zustellung ist at-least-once: Nach erfolgreichem Senden wird mit `CancellationToken.None` getrennt und `Sent` gespeichert. Adressen, an die gesendet wird, prüft `IEmailAddressValidator` (`MailAddressRules`: `AccountRules` und MimeKit), damit eine gespeicherte Adresse nie jede Mail scheitern lässt. `Smtp:Security = None` nur in Development. Besucheradressen getrimmt speichern (Kollation `NO PAD`, sonst findet die Löschung sie nicht). Logs nennen nur IDs, nie Namen, Adressen oder Text von Besuchern, auch nicht auf `Debug` und auch nicht im `LoggingEmailSender`. Neue Speicherorte für Besucherdaten in `PersonalDataService` (Recht auf Löschung) aufnehmen. Ohne `Smtp:Host` werden Mails in Development nur geloggt; außerhalb von Development startet die App nicht (`SmtpOptionsValidator`). Produktions-Tests nutzen `UseUnreachableMailServer()`.
- Bilder: Jede hochgeladene Datei läuft durch `IImageProcessor` (`SkiaImageProcessor`, SkiaSharp/MIT); gespeichert wird nur dessen Ergebnis, nie die Originaldatei. Erlaubt sind nur JPEG, PNG und WebP, erkannt am Inhalt; **nie SVG**. Es gibt **ein** Bildmodell für alle Besitzer: `Image` kennt keinen Besitzer, **die Besitzer verweisen auf ihre Bilder** über eine eigene Zuordnung (`ProductImage` bzw. `EventImage`: `ImageId` als Schlüssel, `SortOrder`, `IsPrimary`). Ein neuer Besitzer bringt Zuordnung und Repository mit und ändert `Image` nicht. Das Repository des Besitzers legt alle Bilder eines Uploads mit Daten und Zuordnung in einer Transaktion an (alle oder keins) und löscht beim Löschen des Besitzers dessen Bilder mit (die Datenbank entfernt nur die Zuordnung); beides sperrt zuerst die Zeile des Besitzers (`ProductRowLock`, `EventRowLock`), Positionen und Hauptbild berechnet das Repository unter dieser Sperre. Auch das Ändern eines Bildes (`UpdateAsync`, setzt u. a. das Hauptbild) nimmt zuerst diese Sperre, sonst kann ein gleichzeitiger Upload ein zweites Hauptbild anlegen. Bilder werden höchstens `Images:MaxConcurrentProcessing` gleichzeitig verarbeitet (`IImageProcessor.ProcessAsync`). Bilddaten liegen in `ImageContents` (`MEDIUMBLOB`), ohne Navigation von `Image`; gelesen werden sie nur einzeln über `IImageRepository`, nachdem das Repository des Besitzers Zugehörigkeit und Sichtbarkeit bestätigt hat. Upload-Endpunkte bekommen `[ImageUploadLimits]` (Limits aus `Images:*`, `413`). Was für alle Besitzer gleich ist, liegt einmal vor und wird nicht kopiert: Prüfen und Umwandeln eines Uploads in `ImageUploadPreparer`, die Regeln für Beschreibung und Reihenfolge in `ImageRules`, die Cache-Dauer öffentlicher Bilder in `ImageCaching.PublicCacheControl`. Den Dateinamen vom Client nie als Pfad verwenden (`ImageUploadPreparer.CleanFileName`). Kein ImageSharp: Release-Builds brauchen dort einen Lizenzschlüssel.

### Deployment

- In `deploy/compose.yaml` veröffentlicht **nur `proxy`** Ports (80/443). Andere Dienste bekommen kein `ports:` (höchstens `expose:`), zur Fehlersuche nur mit `127.0.0.1:`-Präfix; kein `network_mode: host`. Grund: Docker umgeht mit veröffentlichten Ports `ufw`/`firewalld`. `scripts/check-exposed-ports.sh` prüft das (auch in der CI); Tests dazu in `scripts/tests/`.
- Die API vertraut `X-Forwarded-For` nur von `PROXY_IP` (feste Proxy-Adresse im Netz `edge`; andere Container bekommen ihre Adresse aus `EDGE_DYNAMIC_RANGE`). Die Datenbank hängt nur im Netz `backend` (`internal: true`).
- Die .NET-Container laufen als Nicht-Root mit `read_only`, `cap_drop: [ALL]` und `no-new-privileges`. Was die API schreiben muss, kommt als Volume unter `/var/lib/schuelerfirma/` (im Dockerfile anlegen und dem App-Benutzer geben), Temporäres nach `/tmp` (tmpfs).
- Neue Konfiguration, die auf dem Server gebraucht wird: als Variable in `deploy/compose.yaml` durchreichen und mit Platzhalter in `deploy/.env.example` eintragen; Secrets nie in die Compose-Datei.
- Docker-Hub-Images voll qualifiziert angeben (`docker.io/library/...`), sonst scheitert Podman an Kurznamen.
- Die `dotnet-ef`-Version im `backend/Dockerfile` (`DOTNET_EF_VERSION`) mit der EF-Core-Version im API-Projekt aktuell halten.

### Sprache

- Kommunikation mit dem User, Projektdoku (README, CLAUDE.md) und UI-Texte der Webseite: **Deutsch**.
- Code (Bezeichner), Commit-Messages und PR-Titel/-Beschreibungen: **Englisch**.

## Git-Workflow

- `main` ist der stabile Stand, `dev` der Integrationsbranch.
- Neue Features entstehen auf `feature/<name>`-Branches, abgezweigt von `dev`, und gehen per Pull Request zurück nach `dev`.
- Commit-Messages nach Conventional Commits, z. B. `feat(contact-form): add submission endpoint`.
- Für neue Features den Skill **`feature-workflow`** (`.claude/skills/feature-workflow/SKILL.md`) verwenden: Sync mit `dev` → Feature-Branch → Rückfragen → Plan freigeben lassen → Umsetzung → Tests → Doku → Vorschlag einer logischen Commit-Reihenfolge. Der Agent committet, pusht und eröffnet **keinen** PR; das macht der User selbst.
- Keine destruktiven Git-Befehle (`reset --hard`, `clean`, Force-Push) ohne Rückfrage.

## CI und Releases

- `.github/workflows/ci.yml` läuft bei Pushes und PRs auf `main`/`dev`. Die CI prüft nur, ob alles technisch funktioniert, nicht den Code-Stil. Frontend: oxlint und eslint (ohne `--fix`), Type-Check, `npm test`, Build. Backend: `dotnet build` + `dotnet test`, sobald unter `backend/` ein Projekt liegt. Deployment: Tests des Prüfskripts, `scripts/check-exposed-ports.sh` gegen `deploy/compose.yaml` (mit `deploy/.env.example`) und Bau aller Images ohne Push. Vor dem Push dieselben Checks lokal ausführen.
- `.github/workflows/release.yml` nutzt release-please mit getrennter Config pro Branch:
  - `dev` → `release-please-config.dev.json` / `.release-please-manifest.dev.json`, Minor-Bump (v1.1.0 → v1.2.0), kein CHANGELOG, nur GitHub-Release-Notes.
  - `main` → `release-please-config.json` / `.release-please-manifest.json`, Major-Bump (v1.2.0 → v2.0.0), schreibt `CHANGELOG.md`.
  - Nach einem Release auf `main` merged der Workflow `main` automatisch zurück in `dev` und setzt die dev-Version auf die neue Major-Version.
- Ein Release-PR entsteht nur für Conventional Commits mit sichtbarem Typ (`feat`, `fix`, `perf`, `revert`, `refactor`, `docs`, `test`, `build`, `ci`, `style`). `chore`-Commits lösen keinen Release aus.
- Manifeste, `CHANGELOG.md` und Release-PRs (`release-please--branches--*`) nicht von Hand bearbeiten.
