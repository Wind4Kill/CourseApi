using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CourseApi.Domain.Exceptions
{
    public class CredentialsException:BaseException
    {
        public CredentialsException(string message, object? scope):base(message, scope){}
    }
}