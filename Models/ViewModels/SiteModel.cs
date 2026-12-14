namespace ManikantPortFolio.Models.ViewModels;

public record ProfileModel(
    string Name,
    string Headline,
    string Location,
    string Summary,
    string Bio,
    string Education,
    SocialLinks Links,
    string? PortraitUrl,
    string? ResumeUrl
);

public record SocialLinks(string Linkedin, string? Github);

public record ProjectModel(
    string Slug,
    string Title,
    string Category,
    string Problem,
    string Contribution,
    string Workflow,
    string Outcome,
    string[] Tags,
    string? CoverUrl
);

public record ExperienceModel(string Dates, string Role, string Employer, string Summary);

public record SkillModel(string Group, string[] Labels);

public record MetricModel(string Value, string Label, string Context);

public record SiteModel(
    ProfileModel Profile,
    ProjectModel[] Projects,
    ExperienceModel[] Experience,
    SkillModel[] Skills,
    MetricModel[] Metrics,
    FeatureOptions Features
);

public record DetailModel(ProjectModel Project, ProjectModel? Next);
