# Architettura tecnica di Portify

## Stack tecnologico

| Strato | Tecnologia | Note |
|--------|-----------|------|
| UI | WPF + MVVM | `Portify.App`, `net10.0-windows`, `UseWPF=true` |
| Motore | .NET 10 (Windows) | `Portify.PortableEngine`, nessuna dipendenza WPF |
| Dominio | .NET 10 (cross-platform) | `Portify.Core`, solo interfacce e POCO |
| Infrastruttura | SQLite + JSON | `Portify.Infrastructure`, `Microsoft.Data.Sqlite` |
| Test | xUnit | `Portify.Tests` |
| CI/CD | GitHub Actions | Runner `windows-latest`, .NET 10 SDK |
| Installer | WiX v4 | `installer/Portify.wxs` |

## Separazione motore / UI

```
┌─────────────────────────────────────────────────────────────┐
│ Portify.App (WPF)                                           │
│  - MainWindow, ViewModels, XAML, Tema nero                  │
│  - Usa solo IPortableEngine + ServiceLocator                │
└───────────────────────┬─────────────────────────────────────┘
                        │ chiama
                        ▼
┌─────────────────────────────────────────────────────────────┐
│ Portify.Infrastructure                                       │
│  - SqliteAppRepository, Localization, Logging                │
│  - CompositionRoot (DI)                                      │
└───────────────────────┬─────────────────────────────────────┘
                        │ istanzia
                        ▼
┌─────────────────────────────────────────────────────────────┐
│ Portify.PortableEngine                                       │
│  - PortableEngine (IPortableEngine)                          │
│  - CompatibilityChecker                                      │
│  - IconManager, ManifestManager, PathGuard                   │
│  - PortableLauncher (ILauncher)                              │
└───────────────────────┬─────────────────────────────────────┘
                        │ usa
                        ▼
┌─────────────────────────────────────────────────────────────┐
│ Portify.Core                                                 │
│  - Models, Enums, Interfaces, Exceptions                     │
│  - Nessuna dipendenza da framework UI o OS-specific          │
└─────────────────────────────────────────────────────────────┘
```

### Vantaggi della separazione

1. **Evolvibilità**: il motore può aggiungere nuovi formati di installer, nuove euristiche
   di compatibilità, nuovi meccanismi di snapshot, senza che la UI debba essere riscritta.
2. **Riuso**: la stessa DLL `Portify.PortableEngine.dll` può essere consumata da una CLI,
   da un servizio Windows, da un'app MAUI o da un bot.
3. **Testabilità**: i test del motore girano su `net10.0-windows` senza istanziare alcuna
   finestra WPF.
4. **Indipendenza deployment**: il motore può essere distribuito come pacchetto NuGet
   separato.

## Formato del manifest

```json
{
  "id": "abc123",
  "name": "Notepad++",
  "version": "8.6.0",
  "executablePath": "notepad++.exe",
  "iconPath": "Icons\\app.ico",
  "category": 0,
  "portabilityMode": 1,
  "createdAt": "2026-12-09T10:30:00Z",
  "updatedAt": "2026-12-09T10:30:00Z",
  "dependencies": ["vcruntime140.dll"],
  "configurations": {},
  "compatibility": {
    "level": 1,
    "score": 78,
    "issues": [
      { "code": "ABS_PATH", "severity": 1, "message": "..." }
    ]
  },
  "manifestVersion": 1
}
```

## Sicurezza

- **PathGuard**: ogni percorso in input passa per `PathGuard.ValidateAbsolutePath` o
  `ValidateRelativePath`, che rifiutano path traversal, caratteri non validi, segmenti
  `..` non risolvibili.
- **EnsureInsideRoot**: le operazioni di copia/estrazione non possono scrivere fuori
  dalla root del pacchetto.
- **Nessuna esecuzione automatica di installer**: `BuildAsync` in modalità installer copia
  solo l'installer in `App/Installer/`; l'utente è responsabile dell'esecuzione.
- **Nessuna scrittura nel registro**: Portify non modifica il registro di Windows per
  rendere portable un'app.
- **Integrità**: `VerifyAsync` controlla la presenza del manifest, della struttura minima
  e dell'eseguibile principale.

## Localizzazione

- Tutte le stringhe utente passano per `ILocalizationService.GetString(key, args)`.
- Le chiavi sono stringhe stabili (es. `dashboard.title`).
- I file `Resources/Strings.it-IT.json` e `Resources.en-US.json` vengono creati al primo
  avvio in `%APPDATA%/Portify/resources/` e possono essere modificati dall'utente.
- La UI WPF usa `{lex:Localize key}` (vedi `LocalizeExtension`).
- Il cambio lingua richiede il riavvio della MainWindow (vedi `SettingsViewModel.Restart`).
