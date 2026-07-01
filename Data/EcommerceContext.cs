using Microsoft.EntityFrameworkCore;
using EcomerceAPI.models;



namespace EcomerceAPI.Data

{

public class EcommerceContext: DbContext

{
public EcommerceContext(DbContextOptions<EcommerceContext> options): base(options){

}

public DbSet<Product> Products { get; set; }
public DbSet<Category> Categories { get; set; }


} // fin del clase EcommerceContext


}



