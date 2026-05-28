namespace LibNavegation.Interfaces;

public interface INavSections<TSection>
    where TSection : ISection
{
    IReadOnlyList<TSection> Sections { get; }
    TSection? SectionSelected { get; set; }
    
}