using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CourseApi.Domain.Exceptions
{
    public class UserNotFoundException:BaseException
    {
        public UserNotFoundException(string message, object? scope) : base(message, scope){}
    }
}