# Portify

> Portable Application Creator & Manager

**Portify** è un'applicazione Windows desktop che permette di:
- trasformare programmi Windows compatibili in applicazioni portable,
- gestire una libreria personale di applicazioni portable,
- avviare applicazioni senza installazione tradizionale,
- esportare applicazioni su chiavette USB,
- creare backup e ripristinare applicazioni,
- analizzare la compatibilità dei programmi.

Il progetto separa nettamente il **motore di creazione portable** (`Portify.PortableEngine`)
dall'interfaccia grafica (`Portify.App`), in modo che il motore possa evolvere senza dover
riscrivere la UI.

---

## Italiano

### Caratteristiche principali

- **Tema nero** elegante e moderno, accenti blu personalizzabili, angoli arrotondati.
- **Icona personalizzabile**: inserisci `Assets/logo.ico` e verrà usata per eseguibile,
  finestra, collegamenti e installer.
- **Multilingua** (italiano + inglese) con localizzazione centralizzata.
- **Moduli**:
  - **Dashboard** – statistiche libreria + applicazioni recenti.
  - **Portable Manager** – libreria applicazioni, ricerca, avvio.
  - **Portable Creator** – creazione pacchetti portable da cartella o installer.
  - **Compatibility Checker** – analisi dipendenze, DLL, percorsi assoluti, servizi.
  - **Launcher** – avvio applicazioni con gestione argomenti e cartella di lavoro.
  - **USB Manager** – rilevamento, esportazione e sincronizzazione su USB.
  - **Backup Manager** – backup completo/selettivo, ripristino, verifica.
- **Sicurezza**: validazione percorsi, protezione path traversal, verifica integrità,
  nessuna esecuzione automatica di installer.
- **Distribuzione**: versione Installer (WiX/MSI) e versione Portable (ZIP).
- **CI/CD**: pipeline GitHub Actions completa, compilabile dal browser senza installare
  Visual Studio sul proprio PC.

### Architettura

```
Portify/
├── Assets/                        # logo.ico (icona personalizzata)
├── src/
│   ├── Portify.Core/              # Modelli, enumerazioni, interfacce (no UI, no OS dep)
│   ├── Portify.PortableEngine/    # Motore di creazione portable (separato dalla UI)
│   ├── Portify.Infrastructure/    # SQLite, localizzazione, logging, USB, backup
│   └── Portify.App/               # Front-end WPF (MVVM, tema nero)
├── tests/
│   └── Portify.Tests/             # xUnit test su Core/Engine/Infrastructure
├── installer/                     # Portify.wxs (WiX v4) + build.ps1
├── docs/                          # Documentazione tecnica
├── .github/workflows/build.yml    # Pipeline CI/CD
├── Portify.sln
├── global.json                    # .NET 10 LTS
├── Directory.Build.props
├── LICENSE                        # MIT
└── README.md
```

### Perché il motore è separato

L'interfaccia WPF (`Portify.App`) è un "guscio" sottile: raccoglie i parametri dell'utente
e li passa al `IPortableEngine`. Tutta la logica di:
- analisi compatibilità,
- copia dei file,
- generazione manifest,
- gestione icone,
- verifica integrità,

vive in `Portify.PortableEngine`. Questo significa che:
- puoi scrivere una CLI o un servizio che usa lo stesso motore senza toccare la UI;
- puoi evolvere il motore (es. supportare nuovi formati di installer) senza dover
  riscrivere la UI di Portify;
- i test del motore non richiedono alcuna infrastruttura WPF.

### Come creare il repository dal browser GitHub (senza Visual Studio)

1. Vai su <https://github.com/new> e crea un nuovo repository chiamato `Portify`.
2. Carica tutti i file del progetto (trascina l'intera cartella `Portify/` via browser,
   oppure usa GitHub Desktop / `git push` se preferisci).
3. Sostituisci `Assets/logo.ico` con la tua icona (facoltativo).
4. Apri la scheda **Actions** del repository. La pipeline `build` è già configurata.
5. Clicca **Run workflow** per avviare manualmente la compilazione.
6. Al termine, scarica gli artefatti generati (ZIP portable x64 / ARM64) dalla pagina Actions.
7. Per creare una GitHub Release, crea un tag `v1.0.0`: la pipeline pubblicherà
   automaticamente gli artefatti come release.

> Non sono richiesti segreti GitHub. La pipeline usa solo runner pubblici Windows.

### Compilazione locale (opzionale)

```powershell
dotnet restore Portify.sln
dotnet build Portify.sln -c Release
dotnet test Portify.sln -c Release
dotnet publish src/Portify.App/Portify.App.csproj -c Release -r win-x64 --self-contained false -o artifacts/win-x64
```

### Struttura di un'app portable Portify

```
NomeApplicazione/
├── App/                # Binari dell'applicazione
├── Data/               # Dati utente (quando tecnicamente possibile)
├── Launcher/
│   └── manifest.json   # Manifest Portify
└── Icons/
    └── app.ico         # Icona personalizzata
```

Il `manifest.json` contiene: nome, versione, percorso eseguibile, icona, categoria,
data di creazione, configurazioni, dipendenze, modalità di portabilità, informazioni
sulla compatibilità.

### Licenza

MIT – vedi [LICENSE](LICENSE).

---

## English

### Highlights

- **Black-themed** modern UI with customizable blue accents and rounded corners.
- **Custom icon**: drop `Assets/logo.ico` and it will be used for the executable, the main
  window, the installer and the shortcuts.
- **Multilingual** (Italian + English) via a centralized localization service.
- **Modules**: Dashboard, Portable Manager, Portable Creator, Compatibility Checker,
  Launcher, USB Manager, Backup Manager.
- **Security**: path validation, path-traversal protection, integrity checks, no automatic
  installer execution without explicit consent.
- **Distribution**: Installer (WiX/MSI) and Portable (ZIP) editions.
- **CI/CD**: full GitHub Actions pipeline, buildable from the browser without installing
  Visual Studio.

### Why the engine is separated

`Portify.App` (WPF) is just a thin shell that collects user input and forwards it to
`IPortableEngine`. All the heavy lifting – compatibility analysis, file copy, manifest
generation, icon handling, integrity verification – lives in `Portify.PortableEngine`.
This means you can evolve the engine (e.g. add new installer formats) without rewriting
the Portify UI.

### Build from the GitHub web UI

1. Create a new repository at <https://github.com/new> named `Portify`.
2. Upload all project files (drag the whole `Portify/` folder via the web UI).
3. Optionally replace `Assets/logo.ico` with your own icon.
4. Open the **Actions** tab. The `build` pipeline is already configured.
5. Click **Run workflow** to start a build manually.
6. Once finished, download the produced artifacts (x64 / ARM64 portable ZIPs) from the
   Actions page.
7. To create a GitHub Release, push a `v1.0.0` tag: the pipeline will publish artifacts
   to the release automatically.

> No GitHub secrets are required. The pipeline only uses public Windows runners.

### License

MIT – see [LICENSE](LICENSE).
