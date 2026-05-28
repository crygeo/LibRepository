namespace LibServices.AppConfig;

public interface IAppConfigRepository
{
    AppConfig Load();
    void Save(AppConfig config);
}
