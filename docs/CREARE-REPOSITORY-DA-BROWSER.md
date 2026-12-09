# Istruzioni per creare il repository Portify dal browser GitHub

Questa guida mostra come creare e compilare Portify **interamente dal browser**, senza
installare Visual Studio, .NET SDK, Git o altri strumenti sul proprio PC.

## 1. Creare il repository

1. Vai su <https://github.com/new>.
2. **Repository name**: `Portify`.
3. Scegli **Public** o **Private** (la pipeline funziona in entrambi i casi).
4. **NON** inizializzare il repository con README / .gitignore / license: caricheremo
   noi tutti i file.
5. Clicca **Create repository**.

## 2. Caricare i file

### Opzione A – Upload via web UI (semplice, file per file)

1. Nella pagina del repository appena creato, clicca **Add file → Upload files**.
2. Trascina tutti i file del progetto mantenendo la struttura delle cartelle:
   - `Portify.sln`, `global.json`, `Directory.Build.props`, `.gitignore`, `LICENSE`, `README.md`
   - `Assets/`
   - `src/Portify.Core/`, `src/Portify.PortableEngine/`, `src/Portify.Infrastructure/`, `src/Portify.App/`
   - `tests/Portify.Tests/`
   - `installer/`
   - `docs/`
   - `.github/workflows/`
3. Commit con messaggio `Initial import`.

> GitHub Web non supporta l'upload di cartelle vuote. Eventuali cartelle vuote nel progetto
> verranno ignorate: a runtime non sono necessarie perché il codice le crea automaticamente.

### Opzione B – Upload via GitHub Desktop (per cartelle grandi)

Se preferisci un'unica operazione, scarica [GitHub Desktop](https://desktop.github.com/),
clona il repository vuoto in locale, copia i file, commit e push.

## 3. Personalizzare l'icona (opzionale)

1. Sostituisci il file `Assets/logo.ico` con la tua icona (formato .ico, consigliato 256×256).
2. Aggiorna anche `src/Portify.App/Assets/logo.ico` con la stessa icona (è quella usata
   dall'eseguibile WPF).
3. Commit. La pipeline userà automaticamente la nuova icona.

## 4. Avviare la compilazione

1. Apri la scheda **Actions** del repository.
2. Sulla sinistra seleziona il workflow `build`.
3. Clicca **Run workflow** → scegli il branch `main` → **Run workflow**.
4. Attendi il completamento (tipicamente 3-5 minuti).

## 5. Scaricare gli artefatti

1. Apri l'ultima esecuzione della pipeline.
2. In fondo, sotto la sezione **Artifacts**, troverai:
   - `Portify-portable-win-x64` – versione portable per Windows x64 (ZIP).
   - `Portify-portable-win-arm64` – versione portable per Windows ARM64 (ZIP).
   - `test-results` – risultati dei test.
3. Clicca sul nome per scaricare lo ZIP.

## 6. Creare una Release

Per distribuire una versione stabile:

```bash
# Dal browser o da terminale
git tag v1.0.0
git push origin v1.0.0
```

In alternativa, dalla pagina web: **Releases → Draft a new release → Choose a tag →
digita v1.0.0 → Publish release**.

Quando viene creato un tag che inizia con `v`, la pipeline:
1. Compila tutto.
2. Carica gli artefatti ZIP.
3. Crea automaticamente una GitHub Release con gli artefatti allegati.

## 7. Verifica

- I test vengono eseguiti a ogni build. Se falliscono, la pipeline segnala l'errore.
- Il file `test-results.trx` è disponibile come artefatto per l'analisi dettagliata.

## Risoluzione problemi comuni

| Problema | Causa | Soluzione |
|----------|-------|-----------|
| `dotnet restore` fallisce | .NET 10 non disponibile sul runner | La pipeline usa `actions/setup-dotnet` con `10.0.x`; non richiede intervento. |
| Build ARM64 fallisce | SDK non supporta ARM64 publishing | Verificare che il runner sia `windows-latest`. |
| Icona non appare nell'installer | `Assets/logo.ico` mancante | Aggiungere un `.ico` valido. |
| Workflow non parte | File non in `.github/workflows/` | Verifica percorso: deve essere `.github/workflows/build.yml`. |
