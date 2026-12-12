using System;
using System.IO;

public class LocalSaveStore
{
    private readonly string rootDirectory;
    private readonly int currentVersion;
    private readonly int slotCount;
    private readonly Func<SaveData, string> serialize;
    private readonly Func<string, SaveData> deserialize;
    public LocalSaveStore(string rootDirectory, int currentVersion, int slotCount
        ,Func<SaveData,string> serialize,Func<string,SaveData> deserialize)
    {
        this.rootDirectory = rootDirectory;
        this.currentVersion = currentVersion;
        this.slotCount = slotCount;
        this.serialize = serialize;
        this.deserialize = deserialize;
    }
    public string PathFor(int slot)
    {
        return Path.Combine(rootDirectory, $"save_{slot}.json");
    }
    private bool IsValidSlot(int slot)
    {
        return slot>=0&&slot< slotCount;    
    }
    public bool Exists(int slot)
    {
        return IsValidSlot(slot) && File.Exists(PathFor(slot));
    }
    public SaveData Read(int slot)
    {
        if(!Exists(slot))
            return null;
       SaveData data =deserialize(File.ReadAllText(PathFor(slot)));
        return data!=null&&data.version==currentVersion?data:null;
    }
    public void Write(int slot,SaveData data)
    {
        if(!IsValidSlot(slot)||data==null)
            return;
        File.WriteAllText(PathFor(slot),serialize(data));
    }
    public void Delete(int slot)
    {
        if(Exists(slot))
            File.Delete(PathFor(slot));
    }
}
