using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace OrderingSystemApp
{
    public partial class Form2 : Form
    {
        private string connectionString = @"Data Source=Karoshi\SQLEXPRESS;Initial Catalog=DB_Cashiering_Ursabia_IT13;Integrated Security=True";
        private SqlConnection con;
        private List<CartItem> cartItems = new List<CartItem>();
        private Dictionary<int, decimal> productPrices = new Dictionary<int, decimal>();

        public Form2()
        {
            InitializeComponent();
            con = new SqlConnection(connectionString);
        }   

        private void Form2_Load(object sender, EventArgs e)
        {
            LoadProducts();
            InitializeDataGridView();
        }

        private void LoadProducts()
        {
            try
            {
                string query = "SELECT ProductID, ProductName, Price FROM Products ORDER BY ProductName";
                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    SqlDataAdapter sda = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    sda.Fill(dt);

                    // Cache prices for quick lookup
                    foreach (DataRow row in dt.Rows)
                    {
                        int productId = (int)row["ProductID"];
                        decimal price = (decimal)row["Price"];
                        productPrices[productId] = price;
                    }

                    cmbProducts.DataSource = dt;
                    cmbProducts.DisplayMember = "ProductName";
                    cmbProducts.ValueMember = "ProductID";
                    cmbProducts.SelectedIndex = -1;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading products: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void InitializeDataGridView()
        {
            dgvCart.Columns.Clear();
            dgvCart.Columns.Add("ProductID", "Product ID");
            dgvCart.Columns.Add("ProductName", "Product Name");
            dgvCart.Columns.Add("Price", "Unit Price");
            dgvCart.Columns.Add("Quantity", "Quantity");
            dgvCart.Columns.Add("Total", "Total");

            dgvCart.Columns[0].Width = 80;
            dgvCart.Columns[1].Width = 150;
            dgvCart.Columns[2].Width = 100;
            dgvCart.Columns[3].Width = 80;
            dgvCart.Columns[4].Width = 100;
        }

        private void cmbProducts_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cmbProducts.SelectedIndex >= 0 && cmbProducts.SelectedValue != null)
            {
                try
                {
                    if (int.TryParse(cmbProducts.SelectedValue.ToString(), out int productId))
                    {
                        if (productPrices.ContainsKey(productId))
                        {
                            txtPrice.Text = productPrices[productId].ToString("F2");
                        }
                        else
                        {
                            txtPrice.Clear();
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error loading price: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else
            {
                txtPrice.Clear();
            }
        }

        private void btnAddToCart_Click(object sender, EventArgs e)
        {
            if (cmbProducts.SelectedIndex < 0)
            {
                MessageBox.Show("Please select a product!", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!decimal.TryParse(txtPrice.Text, out decimal price) || price <= 0)
            {
                MessageBox.Show("Invalid price!", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                int productId = (int)cmbProducts.SelectedValue;
                string productName = cmbProducts.Text;
                int quantity = (int)nudQuantity.Value;

                var existingItem = cartItems.FirstOrDefault(x => x.ProductID == productId);
                if (existingItem != null)
                {
                    existingItem.Quantity += quantity;
                }
                else
                {
                    cartItems.Add(new CartItem
                    {
                        ProductID = productId,
                        ProductName = productName,
                        Price = price,
                        Quantity = quantity
                    });
                }

                RefreshCart();
                nudQuantity.Value = 1;
                MessageBox.Show("Item added to cart!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error adding to cart: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RefreshCart()
        {
            dgvCart.Rows.Clear();
            decimal subtotal = 0;

            foreach (var item in cartItems)
            {
                decimal itemTotal = item.Price * item.Quantity;
                subtotal += itemTotal;
                dgvCart.Rows.Add(item.ProductID, item.ProductName, item.Price.ToString("C"), item.Quantity, itemTotal.ToString("C"));
            }

            txtSubtotal.Text = subtotal.ToString("C");
            CalculateChange();
        }

        private void btnRemoveItem_Click(object sender, EventArgs e)
        {
            if (dgvCart.SelectedRows.Count == 0)
            {
                MessageBox.Show("Please select an item to remove!", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                int selectedIndex = dgvCart.SelectedRows[0].Index;
                cartItems.RemoveAt(selectedIndex);
                RefreshCart();
                MessageBox.Show("Item removed from cart!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error removing item: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void txtCustomerCash_TextChanged(object sender, EventArgs e)
        {
            CalculateChange();
        }

        private void CalculateChange()
        {
            try
            {
                decimal subtotal = decimal.Parse(txtSubtotal.Text, System.Globalization.NumberStyles.Currency);
                
                if (decimal.TryParse(txtCustomerCash.Text, out decimal customerCash) && customerCash >= 0)
                {
                    decimal change = customerCash - subtotal;
                    txtChange.Text = change.ToString("C");
                }
                else
                {
                    txtChange.Clear();
                }
            }
            catch
            {
                txtChange.Clear();
            }
        }

        private void btnCheckout_Click(object sender, EventArgs e)
        {
            if (cartItems.Count == 0)
            {
                MessageBox.Show("Cart is empty! Add items before checkout.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!decimal.TryParse(txtCustomerCash.Text, out decimal customerCash) || customerCash <= 0)
            {
                MessageBox.Show("Please enter customer cash amount!", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                decimal subtotal = decimal.Parse(txtSubtotal.Text, System.Globalization.NumberStyles.Currency);
                decimal change = customerCash - subtotal;

                if (change < 0)
                {
                    MessageBox.Show($"Insufficient payment! Short by: {Math.Abs(change):C}", "Payment Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string paymentMethod = cmbPaymentMethod.Text;

                SaveSaleToDatabase(subtotal, paymentMethod);

                MessageBox.Show($"Checkout Successful!\n\nSubtotal: {subtotal:C}\nCustomer Cash: {customerCash:C}\nChange: {change:C}\nPayment Method: {paymentMethod}", "Checkout", MessageBoxButtons.OK, MessageBoxIcon.Information);

                btnClear_Click(null, null);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error during checkout: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SaveSaleToDatabase(decimal totalAmount, string paymentMethod)
        {
            try
            {
                string query = "INSERT INTO Sales(SaleDate, TotalAmount, PaymentMethod, Notes, CreatedDate) VALUES (@saleDate, @totalAmount, @paymentMethod, @notes, @createdDate)";
                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@saleDate", DateTime.Now);
                    cmd.Parameters.AddWithValue("@totalAmount", totalAmount);
                    cmd.Parameters.AddWithValue("@paymentMethod", paymentMethod);
                    
                    StringBuilder notes = new StringBuilder();
                    foreach (var item in cartItems)
                    {
                        notes.AppendLine($"{item.ProductName} x{item.Quantity} @ {item.Price:C} = {(item.Price * item.Quantity):C}");
                    }
                    cmd.Parameters.AddWithValue("@notes", notes.ToString());
                    cmd.Parameters.AddWithValue("@createdDate", DateTime.Now);

                    con.Open();
                    cmd.ExecuteNonQuery();
                    con.Close();
                }
            }
            catch (Exception ex)
            {
                if (con.State == ConnectionState.Open)
                    con.Close();
                throw new Exception($"Failed to save sale: {ex.Message}");
            }
        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            cartItems.Clear();
            RefreshCart();
            cmbProducts.SelectedIndex = -1;
            txtPrice.Clear();
            nudQuantity.Value = 1;
            txtCustomerCash.Clear();
            txtChange.Clear();
            cmbPaymentMethod.SelectedIndex = 0;
        }

        public void SetProductData(string productName, string price)
        {
            cmbProducts.Text = productName;
            txtPrice.Text = price;
        }

        private void groupBoxCart_Enter(object sender, EventArgs e)
        {

        }

        private void lblTitle_Click(object sender, EventArgs e)
        {

        }
    }

    public class CartItem
    {
        public int ProductID { get; set; }
        public string ProductName { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
    }
}