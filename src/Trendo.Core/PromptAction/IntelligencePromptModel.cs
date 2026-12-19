using Trendo.Core;

namespace Trendo.Core.PromptAction;

/// <summary>Dünne Hülle um IntelligenceCore.AskAsync. Keine zweite Modellverwaltung.</summary>
public sealed class IntelligencePromptModel(IntelligenceCore core, Func<bool> local) : IPromptModel
{
    public string Name => "Trendo Intelligence";
    public bool IsLocal => local();

    public async Task<string?> CompleteAsync(string system, string user, CancellationToken cancellation)
    {
        if (!IsLocal) return null;
        var answer = await core.AskAsync(new KiRequest(user, system, UseKnowledge: false), cancellation);
        return answer.Ok ? answer.Text : null;
    }

    public static bool Loopback(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url, UriKind.Absolute, out var u)) return false;
        return u.IsLoopback || u.Host is "localhost" or "127.0.0.1" or "::1" or "[::1]";
    }
}

public static class PromptActions
{
    /// <summary>Registrierte Fachadapter. Gesperrte Aktionen bleiben unsupported und schreiben keine Datei.</summary>
    public static IReadOnlyList<IStudioActionAdapter> CreateDefault() =>
        [
            new LetterPromptAdapter(), new SheetPromptAdapter(), new MailSendAdapter(), new MailDraftAdapter(),
            new InvoicePromptAdapter(), new MoneyPayAdapter(), new BusinessPlanAdapter(),
            new SoftwareScaffoldAdapter(), new SoftwarePublishAdapter(),
            new ModelPromptAdapter(), new BlenderPromptAdapter(),
            new GameBrowserAdapter(), new GameUnrealAdapter(), new GameLaunchAdapter(),
            new MediaConvertAdapter(), new MediaUploadAdapter(),
            new CalcNoteAdapter(), new ProjectCreateAdapter(),
            new RoomPlanAdapter(), new CircuitAdapter(), new BeamCheckAdapter(),
            new TwinSeriesAdapter(), new RouteAdapter(),
            new CncMachineAdapter(), new CncFeedAdapter(),
            new StatsAdapter(),
            new KnowledgeRememberAdapter(), new LearnCardAdapter(), new PromptFillAdapter(), new FashionSizeAdapter(),
            new StreamSendAdapter(), new RundownAdapter(), new TvListAdapter(), new SongPlanAdapter(), new FilmOutlineAdapter(), new PodPriceAdapter(), new ConsolePlanAdapter(),
            new SummaryPromptAdapter(), new LogoPromptAdapter(), new PodcastPromptAdapter(), new ComicPromptAdapter(),
            new BookOutlineAdapter(), new AnimTitleAdapter(), new PhotoPlanAdapter(), new ImageAiPlanAdapter(),
            new VideoAiPlanAdapter(), new AgentDraftAdapter(), new ModelQuestionsAdapter(), new TrainClassifierAdapter(),
            new LicenseFetchAdapter(), new LicenseNoteAdapter(),
            new ModelCheckAdapter(), new ScanBlockedAdapter(),
            new CodeProjectAdapter(), new VisionFactsAdapter(), new CiteSourceAdapter(), new DayPlanAdapter(), new KunstVorlageAdapter(), new LebenslaufAdapter(), new KarteAdapter(), new VertragFristAdapter(),
            new DeckDesignAdapter(), new DocScanAdapter(),
            new PdfWerkstattAdapter(), new FormularZuordnenAdapter(),
            new ReferatGliederungAdapter(), new ZeitleisteZeilenAdapter(), // T-0780
            new MatheLoesungAdapter(), new NaturRechnungAdapter(), // T-0781 Wissen & Lernen
            new QuizAnlegenAdapter(), new KursGliederungAdapter(), // T-0779
            new TutorSheetAdapter(), new CodeLearnTaskAdapter(), // T-0782
            new RezeptJsonLdAdapter(), // T-0787
            new StammbaumGedcomAdapter(), // T-0788
            new MahnungTextAdapter(), new ReisekostenAdapter(), new KalkulationAdapter(), // T-0820a
            new DruckSvgAdapter(), new VerkaufsseiteHtmlAdapter(), new NewsletterHtmlAdapter(), // T-0820b
            new SocialPlanAdapter(), new ProduktfotoVorgabenAdapter(), new TerminSeiteAdapter(), // T-0820c
            new SpeicherPruefAdapter(), new AutostartEinschaetzungAdapter(), new EreignisErklaerAdapter(), // T-0821a
            new BluetoothHilfeAdapter(), new DruckerHilfeAdapter(), new RdpDateiAdapter(), // T-0821b
            new AbgleichProfilAdapter(), new SicherungAufbewahrungAdapter(), // T-0821c
            new HeimAblaufAdapter(), new HeizlastAdapter(), new SubnetzAdapter(), // T-0823a
            new PinplanAdapter(), new HolzStuecklisteAdapter(), // T-0823b
            new GartenBedarfAdapter(), new RenovierenFarbeAdapter(), // T-0823c
            new PixelSpielAdapter(), // T-0824a
            new ModSpielAdapter(), // T-0824a
            new MaterialKartenAdapter(), // T-0824b
            new FigurBewegungAdapter(), // T-0824b
            new RundgangHtmlAdapter(), // T-0824b
            new SpielSchleifeAdapter(), // T-0824c
            new BrettWuerfelAdapter(), // T-0824c
            new KonsoleAdapter(), // T-0825a
            new SetupAdapter(), // T-0825a
            new AddonAdapter(), // T-0825a
            new DesktopappAdapter(), // T-0825a
            new AndroidCheckAdapter(), // T-0825b
            new TvSchriftAdapter(), // T-0825b
            new ErwRechteAdapter(), // T-0825b
            new ServerComposeAdapter(), // T-0825c
            new SpielserverListenAdapter(), // T-0825c
            new ChatbotSeiteAdapter(), // T-0825c
            new DokuWebseiteAdapter(), // T-0825c
            new KiPodcastTexteAdapter(), // T-0834
            ..SystemActions.Create()
        ];
}
