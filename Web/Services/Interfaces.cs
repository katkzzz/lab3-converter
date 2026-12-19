using Lab2.Conversion;

interface IUserService
{
    Account? Check(string name, string password);
    object List();
    bool Allowed(string name, string module);
    void Add(NewUser user);
    void Set(Rights rights);
}
interface IPluginCatalog
{
    string Folder
    {
        get;
    }
    IPackageConverter[] List();
    IPackageConverter Find(string id);
    void Load(string path);
}
interface IPackageService
{
    Task<IResult> Upload(HttpContext context);
    IResult Download(HttpContext context, string token);
}

