using System.Collections.Generic;

namespace CPSolutions.Models
{
    public class BidsViewModel
    {
        public List<AcceptedBids> ProductBids { get; set; }
        public List<AcceptedBids> ServiceBids { get; set; }
    }
}