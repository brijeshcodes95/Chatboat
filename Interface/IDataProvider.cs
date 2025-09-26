using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BedrockMvcApp.Interface
{
    public interface IDataProvider
    {
        Task<string> GetDataAsync(string key);
    }
}