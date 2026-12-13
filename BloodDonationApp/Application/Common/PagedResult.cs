using System;
using System.Collections;
using System.Collections.Generic;

namespace BloodDonationApp.Application.Common
{
    public class PagedResult<T> : IEnumerable<T>
    {
        public List<T> Items { get; set; } = new List<T>();
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public int TotalCount { get; set; }
        public int TotalPages => (int)Math.Ceiling((double)TotalCount / (PageSize > 0 ? PageSize : 20));
        public bool HasPreviousPage => Page > 1;
        public bool HasNextPage => Page < TotalPages;

        public IEnumerator<T> GetEnumerator() => Items.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
