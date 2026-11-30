using System.Numerics;
using System.Reflection;
using System.Reflection.Emit;
using Meitou.Content;
using Meitou.Data;
using Meitou.Game.Ui;
using Meitou.Localisation;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Population;
using StandingOrderJob.Tests.Harness;
using Xunit;

namespace StandingOrderJob.Tests.Integration;

/// <summary>Serializes localization tests because <see cref="Loc.Use(GameLanguage)"/> updates process-wide language state.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class LocalizationTestGroup
{
    public const string Name = "Localization";
}

/// <summary>Layer 2 integration tests verifying gettext catalog loading, settings translation, and right-click menu translation across all supported Kenshi languages.</summary>
[Collection(LocalizationTestGroup.Name)]
public sealed class StandHereLocalizationTests
{
    public static TheoryData<string, string, string, string> SupportedNonEnglishLocales => new()
    {
        { "de_DE", "Hier stehen", "Rückkehrdistanz", "Max. Rückkehrdistanz (m)" },
        { "de", "Hier stehen", "Rückkehrdistanz", "Max. Rückkehrdistanz (m)" },
        { "es_ES", "Quedarse aquí", "Distancia de retorno", "Distancia máxima de retorno (m)" },
        { "es", "Quedarse aquí", "Distancia de retorno", "Distancia máxima de retorno (m)" },
        { "fr_FR", "Rester ici", "Distance de retour", "Distance de retour max (m)" },
        { "fr", "Rester ici", "Distance de retour", "Distance de retour max (m)" },
        { "it_IT", "Resta qui", "Distanza di ritorno", "Distanza massima di ritorno (m)" },
        { "it", "Resta qui", "Distanza di ritorno", "Distanza massima di ritorno (m)" },
        { "ja_JP", "ここに立つ", "帰還距離", "最大帰還距離 (m)" },
        { "ja", "ここに立つ", "帰還距離", "最大帰還距離 (m)" },
        { "ko_KR", "여기에 서기", "복귀 거리", "최대 복귀 거리 (m)" },
        { "ko", "여기에 서기", "복귀 거리", "최대 복귀 거리 (m)" },
        { "pt_BR", "Ficar aqui", "Distância de retorno", "Distância máxima de retorno (m)" },
        { "pt", "Ficar aqui", "Distância de retorno", "Distância máxima de retorno (m)" },
        { "ru_RU", "Стоять здесь", "Дистанция возврата", "Макс. дистанция возврата (м)" },
        { "ru", "Стоять здесь", "Дистанция возврата", "Макс. дистанция возврата (м)" },
        { "zh_CN", "站在这里", "返回距离", "最大返回距离 (米)" },
        { "zh", "站在这里", "返回距离", "最大返回距离 (米)" },
    };

    [Fact]
    public void EveryNonEnglishKenshiSteamLanguageHasCatalogAndTranslations()
    {
        string modRoot = LocateModRoot();
        var nonEnglishCodes = GameLanguage.SteamLanguages
            .Select(entry => entry.Code)
            .Where(code => !string.Equals(code, GameLanguage.DefaultCode, StringComparison.OrdinalIgnoreCase))
            .ToArray();

        Assert.NotEmpty(nonEnglishCodes);

        foreach (string localeCode in nonEnglishCodes)
        {
            var translations = new ModTranslations();
            bool isLoaded = translations.Add(modRoot, StandHereTypes.TranslationDomain, localeCode);

            Assert.True(isLoaded, $"Expected gettext catalog for Kenshi language '{localeCode}'.");
            Assert.True(translations.Any);

            string? translatedVerb = translations.Find(StandHereTypes.JobName);
            Assert.False(string.IsNullOrWhiteSpace(translatedVerb), $"Missing Stand Here translation for '{localeCode}'.");
            Assert.NotEqual(StandHereTypes.JobName, translatedVerb);
        }
    }

    [Theory]
    [MemberData(nameof(SupportedNonEnglishLocales))]
    public void ModTranslationsLoadsCatalogForAllSupportedKenshiLocales(
        string localeCode,
        string expectedVerb,
        string expectedSubGroup,
        string expectedSettingLabel)
    {
        string modRoot = LocateModRoot();
        var translations = new ModTranslations();

        bool isLoaded = translations.Add(modRoot, StandHereTypes.TranslationDomain, localeCode);

        Assert.True(isLoaded);
        Assert.True(translations.Any);
        Assert.Equal(expectedVerb, translations.Find(StandHereTypes.JobName));
        Assert.Equal(expectedVerb, translations.Text(StandHereTypes.JobName));
        Assert.Equal(expectedSubGroup, translations.Find("Return distance"));
        Assert.Equal(expectedSettingLabel, translations.Find("Max return distance (m)"));
    }

    [Theory]
    [InlineData("en_GB")]
    [InlineData("pl_PL")]
    public void ModTranslationsFallsBackToEnglishWhenLocaleHasNoCatalog(string localeCode)
    {
        string modRoot = LocateModRoot();
        var translations = new ModTranslations();

        bool isLoaded = translations.Add(modRoot, StandHereTypes.TranslationDomain, localeCode);

        Assert.False(isLoaded);
        Assert.False(translations.Any);
        Assert.Equal(StandHereTypes.JobName, translations.Text(StandHereTypes.JobName));
    }

    [Theory]
    [MemberData(nameof(SupportedNonEnglishLocales))]
    public void ModInitializationTranslatesCharacterMenuVerbAndSettingsForSupportedLocales(
        string localeCode,
        string expectedVerb,
        string expectedSubGroup,
        string expectedSettingLabel)
    {
        VerifyModInitializationForLocale(
            localeCode,
            isDefaultLanguage: false,
            expectedVerb,
            expectedSubGroup,
            expectedSettingLabel,
            expectLocalizedHint: true);
    }

    [Theory]
    [InlineData("en_GB", true)]
    [InlineData("pl_PL", false)]
    public void ModInitializationFallsBackToEnglishMenuVerbAndSettingsForUntranslatedLocales(
        string localeCode,
        bool isDefaultLanguage)
    {
        VerifyModInitializationForLocale(
            localeCode,
            isDefaultLanguage,
            expectedVerb: StandHereTypes.JobName,
            expectedSubGroup: "Return distance",
            expectedSettingLabel: "Max return distance (m)",
            expectLocalizedHint: false);
    }

    static void VerifyModInitializationForLocale(
        string localeCode,
        bool isDefaultLanguage,
        string expectedVerb,
        string expectedSubGroup,
        string expectedSettingLabel,
        bool expectLocalizedHint)
    {
        var previousLanguage = Loc.Language;
        using var stagedFolder = StagedModFolder.Create(LocateModRoot());

        try
        {
            Loc.Use(new GameLanguage(
                Code: localeCode,
                IsDefault: isDefaultLanguage,
                OverlayFolder: null,
                MessagesDirectory: null,
                CoreTranslationFile: null,
                ModTranslationFile: null));

            var database = new GameDatabase();
            var population = new PopulationData { Db = database, Sites = [], Factions = [] };
            var host = ModHost.Load(new ModHostOptions([stagedFolder.ModInfo], database, population, () => null));

            Assert.Empty(host.Refused);
            Assert.Single(host.Mods);
            Assert.Single(host.UiExtensions);
            var settingsGroup = Assert.Single(host.Settings);
            var maxDistanceSetting = Assert.Single(settingsGroup.Settings);

            ModTranslations? registeredTranslations = null;
            var uiHost = new UiHost();
            var registrations = host.RegisterUi((extension, folder, texts) =>
            {
                registeredTranslations = texts;
                return uiHost.Register(extension, folder, texts);
            });
            try
            {
                Assert.Single(registrations);
                Assert.NotNull(registeredTranslations);

                Assert.Equal(expectedSubGroup, registeredTranslations.Text(maxDistanceSetting.SubGroup));
                Assert.Equal(expectedSettingLabel, registeredTranslations.Text(maxDistanceSetting.Label));

                string shownHint = registeredTranslations.Text(maxDistanceSetting.Hint);
                Assert.False(string.IsNullOrWhiteSpace(shownHint));
                if (expectLocalizedHint)
                    Assert.NotEqual(maxDistanceSetting.Hint, shownHint);
                else
                    Assert.Equal(maxDistanceSetting.Hint, shownHint);

                using var testWorld = new MeitouTestWorld(publishSnapshots: true);
                var standPoint = new Vector3(25f, 0f, 15f);
                var character = testWorld.SpawnPlayer("Guard", standPoint);
                testWorld.RunTicks(1);

                var targetSnapshot = Assert.Single(testWorld.World.Snapshot.Characters);
                var enqueuedCommands = new List<SimCommand>();
                var menuContext = new UiMenuContext(
                    targetSnapshot,
                    selected: [character.Id],
                    cursor: Vector2.Zero,
                    shift: () => true,
                    tick: () => testWorld.World.Tick,
                    enqueue: enqueuedCommands.Add);

                var verbs = uiHost.CharacterMenuVerbs(menuContext);
                var standHereVerb = Assert.Single(verbs);
                Assert.Equal(expectedVerb, standHereVerb.Caption);

                standHereVerb.Choose();
                var command = Assert.IsType<StandHereCommand>(Assert.Single(enqueuedCommands));
                Assert.True(command.Permanent);
                Assert.Equal(standPoint, command.Point);
                Assert.Equal([character.Id], command.Recipients);
            }
            finally
            {
                foreach (var registration in registrations)
                    registration.Dispose();
            }
        }
        finally
        {
            Loc.Use(previousLanguage);
        }
    }

    /// <summary>Walks up from the test output directory to find the Standing Order Job repository root containing <c>meitou.json</c> and <c>locale/</c>.</summary>
    static string LocateModRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            string manifestPath = Path.Combine(current.FullName, ModList.CodeManifestFile);
            string localePath = Path.Combine(current.FullName, "locale");
            if (File.Exists(manifestPath) && Directory.Exists(localePath))
                return current.FullName;

            current = current.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate Standing Order Job root containing meitou.json and locale/.");
    }

    /// <summary>Temporary mod folder with real <c>locale/</c> assets and a thin <see cref="IMod"/> shim delegating to <see cref="StandingOrderJobMod"/> so <see cref="ModHost.Load"/> runs end-to-end inside the test process.</summary>
    sealed class StagedModFolder : IDisposable
    {
        readonly string _root;

        StagedModFolder(string root, ModInfo modInfo)
        {
            _root = root;
            ModInfo = modInfo;
        }

        public ModInfo ModInfo { get; }

        public static StagedModFolder Create(string modRoot)
        {
            string root = Directory.CreateTempSubdirectory("standing-order-job-loc-").FullName;
            string modFolder = Directory.CreateDirectory(Path.Combine(root, "StandingOrderJob")).FullName;

            CopyDirectory(Path.Combine(modRoot, "locale"), Path.Combine(modFolder, "locale"));

            // StandingOrderJob.dll is already on the test host's trusted assembly list, so ModHost refuses to load it as a mod assembly directly.
            // Emit a tiny unshipped entry assembly that delegates IMod.Initialize straight to StandingOrderJobMod.
            string probeAssemblyName = $"StandingOrderJobLocalizationProbe_{Guid.NewGuid():N}";
            string probeAssemblyFile = probeAssemblyName + ".dll";
            string probeTypeName = "StandingOrderJobLocalizationProbe";
            EmitDelegatingEntryAssembly(Path.Combine(modFolder, probeAssemblyFile), probeAssemblyName, probeTypeName);

            string manifestJson = $$"""
                {
                  "id": "standing-order-job",
                  "apiVersion": {{ModApi.Version}},
                  "version": "0.1.3",
                  "assemblies": ["{{probeAssemblyFile}}"],
                  "entry": "{{probeTypeName}}"
                }
                """;
            File.WriteAllText(Path.Combine(modFolder, ModList.CodeManifestFile), manifestJson);

            string modFilePath = Path.Combine(modFolder, "StandingOrderJob.mod");
            File.WriteAllBytes(modFilePath, []);

            var modInfo = new ModInfo("StandingOrderJob", modFilePath, ModSource.Local);
            return new StagedModFolder(root, modInfo);
        }

        public void Dispose()
        {
            try
            {
                if (Directory.Exists(_root))
                    Directory.Delete(_root, recursive: true);
            }
            catch (IOException)
            {
                // Loaded assemblies can lock files on non-POSIX filesystems; leave cleanup to OS temp reclamation.
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        static void EmitDelegatingEntryAssembly(string destinationPath, string assemblyName, string typeName)
        {
            var assemblyBuilder = new PersistedAssemblyBuilder(new AssemblyName(assemblyName), typeof(object).Assembly);
            var moduleBuilder = assemblyBuilder.DefineDynamicModule(assemblyName);
            var typeBuilder = moduleBuilder.DefineType(
                typeName,
                TypeAttributes.Public | TypeAttributes.Sealed | TypeAttributes.Class,
                typeof(object),
                [typeof(IMod)]);

            typeBuilder.DefineDefaultConstructor(MethodAttributes.Public);

            var initializeMethod = typeBuilder.DefineMethod(
                nameof(IMod.Initialize),
                MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.Final | MethodAttributes.HideBySig | MethodAttributes.NewSlot,
                typeof(void),
                [typeof(ModContext)]);

            var modCtor = typeof(StandingOrderJobMod).GetConstructor(Type.EmptyTypes)
                ?? throw new InvalidOperationException("StandingOrderJobMod requires a public parameterless constructor.");
            var modInitialize = typeof(StandingOrderJobMod).GetMethod(nameof(IMod.Initialize), [typeof(ModContext)])
                ?? throw new InvalidOperationException("StandingOrderJobMod.Initialize(ModContext) was not found.");

            var il = initializeMethod.GetILGenerator();
            il.Emit(OpCodes.Newobj, modCtor);
            il.Emit(OpCodes.Ldarg_1);
            il.Emit(OpCodes.Callvirt, modInitialize);
            il.Emit(OpCodes.Ret);

            typeBuilder.CreateType();
            assemblyBuilder.Save(destinationPath);
        }

        static void CopyDirectory(string sourceDirectory, string destinationDirectory)
        {
            Directory.CreateDirectory(destinationDirectory);
            foreach (string file in Directory.EnumerateFiles(sourceDirectory))
            {
                File.Copy(file, Path.Combine(destinationDirectory, Path.GetFileName(file)), overwrite: true);
            }

            foreach (string subDirectory in Directory.EnumerateDirectories(sourceDirectory))
            {
                CopyDirectory(subDirectory, Path.Combine(destinationDirectory, Path.GetFileName(subDirectory)));
            }
        }
    }
}
