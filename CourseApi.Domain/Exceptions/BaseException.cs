using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CourseApi.Domain.Exceptions
{
    public class BaseException:Exception
    {
        public object? Scope { get; set; }
        public BaseException(string message, object? scope=null) : base(message)
        {
            Scope = scope;
        }
        
        public BaseException(string message, Exception innerException, object? scope=null):base(message,innerException)
        {
            Scope = scope;
        }
        

    }
}