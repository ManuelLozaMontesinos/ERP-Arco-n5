using System;
using ESD.Core.Service.DTO;

namespace ESD.ERP.DTO
{
	public class CargoPersonalDTO : DTOBase
	{
		public override int Id => CargoPersonalId;
		public int CargoPersonalId { get; set; }
		public string Codigo { get; set; }
		public string Nombre { get; set; }
		public int? AreaId { get; set; }
		public string AreaNombre { get; set; }
		public string Estado { get; set; }
		public int UsuarioCreacionId { get; set; }
		public DateTime FechaCreacion { get; set; }
		public int? UsuarioModificacionId { get; set; }
		public DateTime? FechaModificacion { get; set; }

	}
}
