# Creating and Subscribing to a Catalog

A 7th Heaven catalog is an XML file that lists mods and their download metadata. Host the finished file at a stable, publicly accessible URL, then subscribe to that URL in 7th Heaven's General Settings.

## Minimal Catalog Example

```xml
<?xml version="1.0" encoding="utf-8"?>
<Catalog Name="Example Catalog">
  <Mods>
    <Mod>
      <ID>8db9ba1a-99ec-4d07-9341-8f87e4ab07e7</ID>
      <Name>Example Mod</Name>
      <Author>Example Author</Author>
      <Description>A short description shown in Browse Catalog.</Description>
      <Category>Gameplay</Category>
      <Link>https://example.com/example-mod</Link>
      <DonationLink />
      <MetaVersion>1.00</MetaVersion>
      <Tags>
        <string>Gameplay</string>
      </Tags>
      <GameLanguage>EN, FR, DE, ES, JA</GameLanguage>

      <LatestVersion>
        <DownloadSize>1048576</DownloadSize>
        <Link>iros://Url/https$example.com/downloads/example-mod.iro</Link>
        <Version>1.00</Version>
        <ReleaseDate>2026-10-03T00:00:00</ReleaseDate>
        <CompatibleGameVersions>All</CompatibleGameVersions>
        <PreviewImage />
        <ReleaseNotes>Initial release.</ReleaseNotes>
      </LatestVersion>
    </Mod>
  </Mods>
</Catalog>
```

The `ID` must be the same GUID used by the mod's `mod.xml` and should remain stable across catalog updates. Update `LatestVersion/Version` when publishing a new mod release. Increase `MetaVersion` when changing catalog metadata without changing the downloadable mod version.

## Generating a Mod ID

For a new mod, generate a GUID (also called a UUID) using either method:

- **Offline:** Open Windows PowerShell and run `[guid]::NewGuid().ToString()`.
- **Online:** Visit [UUID Generator](https://www.uuidgenerator.net/), then copy the generated Version 4 UUID.

Use the same generated ID in the catalog's `<Mod><ID>` and the root `<ID>` of the mod's `mod.xml`. Generate a different ID for each new mod, but reuse the existing ID for updates and patches.

## Catalog XML Reference

The file is deserialized by 7th Heaven's catalog model. XML element names and nesting matter.

| Element or attribute | Meaning |
|---|---|
| `<Catalog Name="...">` | Root element. The `Name` attribute is the subscription's display name. |
| `<Mods>` | Contains one or more `<Mod>` entries. |
| `<ID>` | Stable mod GUID; match it to the mod's own `mod.xml`. |
| `<Name>`, `<Author>`, `<Description>`, `<Category>` | Mod details shown in Browse Catalog. Use a category recognized by 7th Heaven when possible. |
| `<Link>` | Optional web page for information about the mod. This is separate from its download link. |
| `<DonationLink>` | Optional donation URL. |
| `<MetaVersion>` | Catalog metadata revision. Increase it to publish metadata changes independently of the downloadable mod version. |
| `<Tags><string>...</string></Tags>` | Optional tags used for catalog filtering. Repeat `<string>` for additional tags. |
| `<GameLanguage>` | Optional language compatibility metadata. See [Game Language](#game-language). |
| `<LatestVersion>` | Information for the current downloadable release. |
| `<LatestVersion><DownloadSize>` | Download size in Kilobyte (KB) |
| `<LatestVersion><Link>` | One or more download locations. Repeat `<Link>` to offer mirrors. These are 7th Heaven links, commonly `iros://Url/https$host/path/file.iro`. |
| `<LatestVersion><Version>` | Mod release version, such as `1.00` or `1.10`. |
| `<LatestVersion><ReleaseDate>` | Release date in a format parseable as a date; ISO 8601 is recommended. |
| `<LatestVersion><CompatibleGameVersions>` | Game edition compatibility flags: `Original`, `Rerelease`, `Steam`, or `All`. This is distinct from game language. |
| `<LatestVersion><PreviewImage>` | Optional preview image metadata. |
| `<LatestVersion><ReleaseNotes>` | Optional notes for the current release. |
| `<Requirement>` | Optional mod dependency. Include a `<ModID>` GUID and a user-facing `<Description>`. |
| `<Patch VerFrom="..." VerTo="..." DownloadSize="...">link</Patch>` | Optional incremental update patch. `VerFrom` may list source versions separated by commas; `VerTo` is the target version; the element text is the patch download link. |

`LatestVersion` also accepts `<ExtractInto>`, `<ExtractSubFolder>`, and repeated `<ApplyPatch>` elements for advanced packaging and update behavior.

## Translating Display Text

The selected **7th Heaven application language**, not the game's language, determines which text is displayed. Repeat `Name`, `Author`, `Description`, `Link`, and `DonationLink` inside a `<Mod>`, `ReleaseNotes` and `PreviewImage` inside `<LatestVersion>`, and `Description` inside a `<Requirement>` with a `lang` attribute. Keep each translation in the same parent as its default value:

```xml
<Mod>
  <ID>8db9ba1a-99ec-4d07-9341-8f87e4ab07e7</ID>
  <!-- Default language -->
  <Name>Example Mod</Name>
  <Author>Example Team</Author>
  <Description>An example mod.</Description>
  <Link>https://example.com/en/mod</Link>
  <DonationLink>https://example.com/en/support</DonationLink>
  <!-- Italian -->
  <Name lang="it">Mod di esempio</Name>
  <Author lang="it">Gruppo di esempio</Author>
  <Description lang="it">Un esempio.</Description>
  <Link lang="it">https://example.com/it/mod</Link>
  <DonationLink lang="it">https://example.com/it/support</DonationLink>
  <!-- Remaining metadata -->
  <LatestVersion>
    <Version>1.00</Version>
    <ReleaseNotes>Initial release.</ReleaseNotes>
    <PreviewImage>https://example.com/en/preview.png</PreviewImage>
    <ReleaseNotes lang="it">Prima versione.</ReleaseNotes>
    <PreviewImage lang="it">https://example.com/it/preview.png</PreviewImage>
  </LatestVersion>
</Mod>
```

Every translated element needs its own `lang` attribute. Supported application language codes are `en`, `fr`, `de`, `es`, `gr` (Greek; `el` is also accepted), `it`, `ja`, `zh`, and `pt-BR` (Brazilian Portuguese; `br` is also accepted). Codes are case-insensitive. Regional variants such as `it-IT` match their base language.

For each field independently, 7th Heaven chooses the matching language, then the element without `lang`, then `lang="en"`. Provide an untagged or English value for every field so it has a fallback. Group entries by language within each parent, as above. The catalog's `Name` attribute, categories, tags, IDs, download and patch links, and game compatibility are not translated; repeated download links remain mirrors.

See [Translating Mod Text](MODS.md#translating-mod-text) for translating the mod's own manifest and configuration options. Catalog and manifest translations are maintained separately.

## Publishing an Update Patch

First [create and test an `.irop` patch](MODS.md#creating-an-update-patch) from the original and updated `.iro` files. Upload both the full updated `.iro` and the `.irop` to direct download URLs.

For example, to update version `1.00` to `1.10`, update the existing catalog `<Mod>` entry:

```xml
<LatestVersion>
  <DownloadSize>1048576</DownloadSize>
  <Link>iros://Url/https$example.com/downloads/example-mod-1.10.iro</Link>
  <Version>1.10</Version>
  <ReleaseDate>2026-10-03T00:00:00</ReleaseDate>
  <CompatibleGameVersions>All</CompatibleGameVersions>
  <ReleaseNotes>Updated release.</ReleaseNotes>
</LatestVersion>
<Patch VerFrom="1.00" VerTo="1.10" DownloadSize="65536">iros://Url/https$example.com/downloads/example-mod-1.00-to-1.10.irop</Patch>
```

`<Patch>` belongs directly inside `<Mod>`, alongside `<LatestVersion>`. Replace the URLs and sizes with your files' details. Keep the mod ID unchanged, and make `VerTo` match both `LatestVersion/Version` and the updated `mod.xml` version.

An installed `1.00` mod uses the matching patch; if no patch matches, 7th Heaven downloads the full `.iro`. For a new installation, 7th Heaven downloads the full `.iro` and then applies the listed patches, so test that path too. The single patch created from these two archives can safely be applied to the full updated archive. Do not list different patches with the same `VerTo` as independent steps: 7th Heaven treats them as alternative links. Test any multi-patch setup carefully before publishing.

## Game Language

Add one or more `<GameLanguage>` elements directly inside the catalog `<Mod>` entry, alongside `<Name>` and `<LatestVersion>`. Separate multiple codes in one element with commas; repeated elements are also supported. Codes are case-insensitive and are normalized to `EN`, `FR`, `DE`, `ES`, `JA`, and `ANY`.

| Code | Language |
|---|---|
| `EN` | English |
| `FR` | French |
| `DE` | German |
| `ES` | Spanish |
| `JA` | Japanese |
| `ANY` | Any game language (wildcard) |

```xml
<GameLanguage>EN, FR</GameLanguage>
<GameLanguage>DE, ES, JA</GameLanguage>
<GameLanguage>ANY</GameLanguage>
```

`ANY` is a wildcard that matches every selected game language and is intended for mods that support all languages. If no codes are provided, the entry defaults to English only. The selected game language is used to disable incompatible entries in Browse Catalog while keeping them visible. This catalog metadata should match the languages declared by the mod's own `mod.xml`. `ANY` is metadata only and is not a selectable game language.

## Create a Catalog

1. Create an XML file using the example and reference above, and give the catalog a name.
2. Add a `<Mod>` entry for each mod, using the same GUID as its `mod.xml`.
3. Add release metadata and one or more `iros://` download links for each package.
4. Add `<GameLanguage>` entries where needed.
5. Upload the XML file to a stable host that 7th Heaven can download directly. Keep the URL stable when updating the catalog.

The catalog only describes the mod and where to download it; it does not host the mod package. Make sure every download URL is reachable and points to the intended file.

## Subscribe in 7th Heaven

1. Open **Settings > General Settings**.
2. In **Catalog Subscriptions**, click the **plus** button.
3. Enter the catalog's `iros://` URL, then click **Save** in the subscription dialog. For a direct HTTPS-hosted XML file, use this format:

   ```text
   iros://Url/https$example.com/catalog.xml
   ```

   Replace the example URL with the direct URL to the hosted XML file. The `https$` prefix represents `https://`.
4. 7th Heaven downloads the catalog to resolve its display name. Save the General Settings changes, then open **Browse Catalog** and refresh if the catalog does not appear immediately.

The subscription URL must begin with `iros://`. A normal `https://...` URL pasted directly into the subscription field is not accepted. The catalog XML must be downloadable without an interactive sign-in page.

After a catalog refresh finishes, **My Mods** automatically checks for mod updates using each mod's update settings. A separate refresh in **My Mods** is not needed.
